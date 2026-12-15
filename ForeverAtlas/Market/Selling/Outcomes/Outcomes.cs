using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Selling.Outcomes;

/// <summary>One unsold return, kept apart from the invoices that feed the cash ledger.</summary>
[ReadModel]
public record ReturnedAuctionMail(
    AuctionMailRecordId Id, WorkspaceId WorkspaceId, CharacterId CharacterId, AuctionMailKind Kind,
    string? ItemName, int? ItemId, DateTimeOffset ObservedAt, bool IsSample, int? Quantity = null)
{
    public static ReturnedAuctionMail? Reduce(WorkspaceItemRemoved removed, ReturnedAuctionMail? current) => null;
    public static ReturnedAuctionMail? Reduce(AuctionMailRecordRemovedWithWorkspace removed, ReturnedAuctionMail? current) => null;

    public static ReturnedAuctionMail Reduce(PersonalAuctionExpiryObserved observed, ReturnedAuctionMail? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.CharacterId,
            AuctionMailKind.Expired, observed.ItemName, observed.ItemId, observed.ObservedAt, observed.IsDemo, observed.Quantity);

    public static ReturnedAuctionMail Reduce(PersonalAuctionCancellationObserved observed, ReturnedAuctionMail? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.CharacterId,
            AuctionMailKind.Cancelled, observed.ItemName, observed.ItemId, observed.ObservedAt, observed.IsDemo, observed.Quantity);
}

public record ObservedItemOutcomes(
    string Key, int? ItemId, string? ItemName, int Sold, int Expired, int Cancelled, int SampleSize,
    decimal SellThrough, decimal? ExpiryEstimate, bool UsesJournalator, bool UsesAtlasMail);

/// <summary>Imported auction outcomes, not a count of every listing or a prediction at a particular price.</summary>
[ReadModel]
public record AuctionOutcomeHistory(int WindowDays, int MinimumOutcomes, ObservedItemOutcomes[] Rows)
{
    internal const int Days = 30;
    internal const int Minimum = 10;
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    public static ISubject<AuctionOutcomeHistory> AuctionOutcomesInWorkspace(
        WorkspaceId workspaceId, CharacterId? characterId, ItemKey? itemId, IReadModels models, TimeProvider clock) =>
        Observe(workspaceId, new(characterId, itemId?.Value), models, clock);

    static ISubject<AuctionOutcomeHistory> Observe(WorkspaceId workspaceId, OutcomeFilter filter, IReadModels models, TimeProvider clock) =>
        workspaceId is null || workspaceId == WorkspaceId.NotSet
            ? new BehaviorSubject<AuctionOutcomeHistory>(new(Days, Minimum, []))
            : Observable.CombineLatest(
                Evidence(workspaceId, models),
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (evidence, _) => Summarize(evidence, filter, clock.GetUtcNow().AddDays(-Days), clock.GetUtcNow()))
                .Scan((previous, current) => previous.Rows.SequenceEqual(current.Rows) ? previous : current)
                .DistinctUntilChanged()
                .AsLiveQuery();

    internal static IObservable<OutcomeEvidence> Evidence(WorkspaceId workspaceId, IReadModels models) => Observable.CombineLatest(
        models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId),
        models.Observe<JournalatorLogBook>(book => book.Id == workspaceId),
        models.Observe<AuctionMailOutcome>(mail => mail.WorkspaceId == workspaceId && !mail.IsSample),
        models.Observe<ReturnedAuctionMail>(mail => mail.WorkspaceId == workspaceId && !mail.IsSample),
        (workspaces, books, invoices, returns) => new OutcomeEvidence(workspaces.FirstOrDefault(), books.FirstOrDefault(), invoices, returns));

    internal static AuctionOutcomeHistory Summarize(OutcomeEvidence evidence, OutcomeFilter filter, DateTimeOffset from, DateTimeOffset now,
        Action<string, IEnumerable<Observation>>? collectEvidence = null)
    {
        var rows = Select(evidence, filter, from, now).Outcomes
            .GroupBy(entry => entry.Item, entry => entry.Row)
            .Select(group =>
            {
                collectEvidence?.Invoke(group.Key.Key, group);
                return Count(group.Key, group);
            })
            .OrderByDescending(row => row.SampleSize).ThenBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.Key, StringComparer.Ordinal);
        return new(Days, Minimum, [.. rows]);
    }

    /// <summary>The outcomes the counts are built from, after the roster, window, source precedence and filter. Postings are asks, never outcomes.</summary>
    internal static OutcomeSelection Select(OutcomeEvidence evidence, OutcomeFilter filter, DateTimeOffset now) =>
        Select(evidence, filter, now.AddDays(-Days), now);

    internal static OutcomeSelection Select(OutcomeEvidence evidence, OutcomeFilter filter, DateTimeOffset from, DateTimeOffset now)
    {
        if (evidence.Workspace is not { IsDeleted: false, IsDemo: false } workspace) return new([], []);

        var members = workspace.CharacterIds.ToHashSet();
        var logs = (evidence.Book?.Logs ?? []).Where(log => members.Contains(log.CharacterId.Value)).ToArray();
        var invoices = evidence.Invoices.Where(row => members.Contains(row.CharacterId.Value)).ToArray();
        var returns = evidence.Returns.Where(row => members.Contains(row.CharacterId.Value)).ToArray();
        var names = ResolveNames(logs, invoices, returns);
        bool InWindow(DateTimeOffset at) => at >= from && at <= now;
        var journal = JournalatorObservations(logs).Where(row => InWindow(row.At)).ToArray();
        var sold = invoices.Where(row => row.Kind == AuctionMailKind.Sale && !row.IsPending && InWindow(row.ObservedAt))
            .Select(row => new Observation(row.CharacterId, row.Kind, row.ItemName, row.ItemId?.Value, row.ObservedAt, false, row.Quantity, row.GrossCopper));
        var unsold = returns.Where(row => InWindow(row.ObservedAt))
            .Select(row => new Observation(row.CharacterId, row.Kind, row.ItemName, row.ItemId, row.ObservedAt, false))
            .ToArray();
        var outcomes = PreferJournalator(journal, sold, unsold)
            .Where(row => filter.CharacterId is null || row.CharacterId == filter.CharacterId)
            .Select(row => new IdentifiedOutcome(Identify(row, names), row))
            .Where(entry => filter.ItemId is null || entry.Item.Id == filter.ItemId);
        return new([.. outcomes], [.. Postings(logs, names)]);
    }

    // A posting without an item ID, a stack size or a buyout cannot be compared with an outcome.
    static IEnumerable<LoggedPosting> Postings(IEnumerable<JournalatorCharacterLog> logs, IReadOnlyDictionary<string, int> names) =>
        logs.SelectMany(log => log.Rows.Select(row => Posting(log.CharacterId, row, names))).OfType<LoggedPosting>();

    static LoggedPosting? Posting(CharacterId characterId, JournalatorLogRow row, IReadOnlyDictionary<string, int> names)
    {
        if (row is not { Kind: JournalatorRowKind.AuctionPosted, Quantity: { } quantity and > 0, BuyoutCopper: { } buyout and > 0 }) return null;
        if (row.ItemId is { } id || names.TryGetValue(NameKey(row.ItemName), out id)) return new(characterId, id, quantity, buyout, row.At);
        return null;
    }

    static IEnumerable<Observation> PreferJournalator(Observation[] journal, IEnumerable<Observation> sold, Observation[] unsold)
    {
        // Mail lacks a listing ID, and its first-seen time differs from Journalator's removal time.
        // Choose once per character for the entire window, before any item filter or name matching.
        var logged = journal.Select(row => row.CharacterId).ToHashSet();
        var withReturns = unsold.Select(row => row.CharacterId).ToHashSet();
        return journal.Concat(sold.Where(row => withReturns.Contains(row.CharacterId)).Concat(unsold)
            .Where(row => !logged.Contains(row.CharacterId)));
    }

    static IEnumerable<Observation> JournalatorObservations(IEnumerable<JournalatorCharacterLog> logs) => logs.SelectMany(log => log.Rows
        .Where(row => IsOutcome(row.Kind))
        .Select(row => new Observation(log.CharacterId, JournalatorKind(row.Kind), row.ItemName, row.ItemId, row.At, true, row.Quantity,
            row.Kind == JournalatorRowKind.AuctionSale ? row.GrossCopper : null)));

    static bool IsOutcome(JournalatorRowKind kind) => kind is
        JournalatorRowKind.AuctionSale or JournalatorRowKind.AuctionExpired or JournalatorRowKind.AuctionCancelled;

    static AuctionMailKind JournalatorKind(JournalatorRowKind kind) => kind switch
    {
        JournalatorRowKind.AuctionSale => AuctionMailKind.Sale,
        JournalatorRowKind.AuctionExpired => AuctionMailKind.Expired,
        JournalatorRowKind.AuctionCancelled => AuctionMailKind.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not an auction outcome.")
    };

    // Posting and purchase rows can identify a name, but never contribute an outcome.
    static Dictionary<string, int> ResolveNames(
        IEnumerable<JournalatorCharacterLog> logs, IEnumerable<AuctionMailOutcome> invoices, IEnumerable<ReturnedAuctionMail> returns) =>
        IdsByName(logs.SelectMany(log => log.Rows).Select(row => (row.ItemName, row.ItemId))
            .Concat(invoices.Select(row => (row.ItemName, row.ItemId?.Value)))
            .Concat(returns.Select(row => (row.ItemName, row.ItemId))));

    internal static Dictionary<string, int> IdsByName(IEnumerable<(string? ItemName, int? ItemId)> rows) => rows
        .Where(row => row.ItemId is not null && !string.IsNullOrWhiteSpace(row.ItemName))
        .GroupBy(row => NameKey(row.ItemName))
        .Select(group => (group.Key, Ids: group.Select(row => row.ItemId!.Value).Distinct().Take(2).ToArray()))
        .Where(group => group.Ids.Length == 1)
        .ToDictionary(group => group.Key, group => group.Ids[0]);

    internal static string NameKey(string? name) => name?.Trim().ToUpperInvariant() ?? string.Empty;

    static ItemIdentity Identify(Observation row, IReadOnlyDictionary<string, int> names)
    {
        var name = NameKey(row.ItemName);
        var id = row.ItemId ?? (names.TryGetValue(name, out var resolved) ? resolved : (int?)null);
        return id is not null ? new(id, string.Empty) : new(null, name);
    }

    static ObservedItemOutcomes Count(ItemIdentity item, IEnumerable<Observation> rows)
    {
        var counts = rows.CountBy(row => row.Kind).ToDictionary(pair => pair.Key, pair => pair.Value);
        var sold = counts.GetValueOrDefault(AuctionMailKind.Sale);
        var expired = counts.GetValueOrDefault(AuctionMailKind.Expired);
        var cancelled = counts.GetValueOrDefault(AuctionMailKind.Cancelled);
        var sampleSize = sold + expired + cancelled;
        var name = rows.Where(row => !string.IsNullOrWhiteSpace(row.ItemName)).MaxBy(row => row.At)?.ItemName;
        return new(item.Key, item.Id, name, sold, expired, cancelled, sampleSize, (decimal)sold / sampleSize,
            sampleSize >= Minimum && item.Id is not null ? (decimal)expired / sampleSize : null,
            rows.Any(row => row.IsJournalator), rows.Any(row => !row.IsJournalator));
    }

    internal sealed record OutcomeEvidence(
        WorkspaceContents? Workspace, JournalatorLogBook? Book, IEnumerable<AuctionMailOutcome> Invoices, IEnumerable<ReturnedAuctionMail> Returns);

    internal readonly record struct OutcomeFilter(CharacterId? CharacterId, int? ItemId);

    /// <summary>Quantity is the stack size when the source reports it. Gross is the price a sale realized for the whole stack.</summary>
    internal sealed record Observation(
        CharacterId CharacterId, AuctionMailKind Kind, string? ItemName, int? ItemId, DateTimeOffset At, bool IsJournalator,
        int? Quantity = null, long? GrossCopper = null);

    internal sealed record IdentifiedOutcome(ItemIdentity Item, Observation Row);

    /// <summary>A Journalator posting with a buyout for the whole stack, logged when it was posted.</summary>
    internal sealed record LoggedPosting(CharacterId CharacterId, int ItemId, int Quantity, long BuyoutCopper, DateTimeOffset At);

    internal sealed record OutcomeSelection(IdentifiedOutcome[] Outcomes, LoggedPosting[] Postings);

    internal readonly record struct ItemIdentity(int? Id, string Name)
    {
        internal string Key => Id is { } id ? $"id:{id.ToString(CultureInfo.InvariantCulture)}" : $"name:{Name}";
    }
}

/// <summary>
/// Observed auction outcomes inside a Recap calendar period or a Today visit window. It uses the same sources and
/// per-character source choice as <see cref="AuctionOutcomeHistory"/>. Demo workspaces hold no outcome history.
/// </summary>
[ReadModel]
public record AuctionOutcomePeriod(int MinimumOutcomes, ObservedItemOutcomes[] Rows, bool IsDemo, string? InputError = null)
{
    public static ISubject<AuctionOutcomePeriod> AuctionOutcomesInPeriod(
        WorkspaceId workspaceId, string startDate, string endDate, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        var minimum = AuctionOutcomeHistory.Minimum;
        if (!TryDate(startDate, out var start) || !TryDate(endDate, out var end) || end.DayNumber - start.DayNumber is < 0 or > 6)
        {
            return new BehaviorSubject<AuctionOutcomePeriod>(new(minimum, [], false, "Choose a range of up to seven calendar dates."));
        }

        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
        {
            return new BehaviorSubject<AuctionOutcomePeriod>(new(minimum, [], false, "Enter a recognized time zone."));
        }

        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return new BehaviorSubject<AuctionOutcomePeriod>(new(minimum, [], false));

        var from = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(start.ToDateTime(TimeOnly.MinValue), zone), TimeSpan.Zero);
        var to = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(end.AddDays(1).ToDateTime(TimeOnly.MinValue), zone), TimeSpan.Zero);
        return ObservePeriod(workspaceId, from, to, models, clock);
    }

    public static ISubject<AuctionOutcomePeriod> AuctionOutcomesInVisit(
        WorkspaceId workspaceId, string previousVisit, string currentVisit, IReadModels models, TimeProvider clock)
    {
        if (!TryVisitTime(previousVisit, out var from) || !TryVisitTime(currentVisit, out var to) || from >= to)
        {
            return new BehaviorSubject<AuctionOutcomePeriod>(new(AuctionOutcomeHistory.Minimum, [], false, "Choose a valid visit window."));
        }

        if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
        {
            return new BehaviorSubject<AuctionOutcomePeriod>(new(AuctionOutcomeHistory.Minimum, [], false));
        }

        // The visit window excludes its start so adjacent digests do not count the same outcome twice.
        return ObservePeriod(workspaceId, from.AddTicks(1), to, models, clock);
    }

    static ISubject<AuctionOutcomePeriod> ObservePeriod(
        WorkspaceId workspaceId, DateTimeOffset from, DateTimeOffset to, IReadModels models, TimeProvider clock) =>
        AuctionOutcomeHistory.Evidence(workspaceId, models)
            .Select(evidence => SummarizePeriod(evidence, from, to, clock.GetUtcNow()))
            .AsLiveQuery();

    internal static AuctionOutcomePeriod SummarizePeriod(AuctionOutcomeHistory.OutcomeEvidence evidence, DateTimeOffset from,
        DateTimeOffset to, DateTimeOffset now, Action<string, IEnumerable<AuctionOutcomeHistory.Observation>>? collectEvidence = null)
    {
        var summary = AuctionOutcomeHistory.Summarize(evidence, new(null, null), from, to < now ? to : now, collectEvidence);
        return new(summary.MinimumOutcomes, summary.Rows, evidence.Workspace?.IsDemo ?? false);
    }

    static bool TryDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    internal const string VisitTimeFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    internal static bool TryVisitTime(string? value, out DateTimeOffset at) =>
        DateTimeOffset.TryParseExact(value, VisitTimeFormat, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out at);
}
