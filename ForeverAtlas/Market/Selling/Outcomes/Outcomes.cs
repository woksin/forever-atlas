using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Selling.Outcomes;

/// <summary>One unsold return, kept apart from the invoices that feed the cash ledger.</summary>
[ReadModel]
public record ReturnedAuctionMail(
    AuctionMailRecordId Id, WorkspaceId WorkspaceId, CharacterId CharacterId, AuctionMailKind Kind,
    string? ItemName, int? ItemId, DateTimeOffset ObservedAt, bool IsSample)
{
    public static ReturnedAuctionMail? Reduce(WorkspaceItemRemoved removed, ReturnedAuctionMail? current) => null;

    public static ReturnedAuctionMail Reduce(PersonalAuctionExpiryObserved observed, ReturnedAuctionMail? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.CharacterId,
            AuctionMailKind.Expired, observed.ItemName, observed.ItemId, observed.ObservedAt, observed.IsDemo);

    public static ReturnedAuctionMail Reduce(PersonalAuctionCancellationObserved observed, ReturnedAuctionMail? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.CharacterId,
            AuctionMailKind.Cancelled, observed.ItemName, observed.ItemId, observed.ObservedAt, observed.IsDemo);
}

public record ObservedItemOutcomes(
    string Key, int? ItemId, string? ItemName, int Sold, int Expired, int Cancelled, int SampleSize,
    decimal SellThrough, decimal? ExpiryEstimate, bool UsesJournalator, bool UsesAtlasMail);

/// <summary>Imported auction outcomes, not a count of every listing or a prediction at a particular price.</summary>
[ReadModel]
public record AuctionOutcomeHistory(int WindowDays, int MinimumOutcomes, ObservedItemOutcomes[] Rows)
{
    const int Days = 30;
    const int Minimum = 10;
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    public static ISubject<AuctionOutcomeHistory> AuctionOutcomesInWorkspace(
        WorkspaceId workspaceId, CharacterId? characterId, int? itemId, IReadModels models, TimeProvider clock) =>
        Observe(workspaceId, new(characterId, itemId), models, clock);

    internal static IObservable<OutcomeEvidence> ObserveEvidence(WorkspaceId workspaceId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId),
            models.Observe<JournalatorLogBook>(book => book.Id == workspaceId),
            models.Observe<AuctionMailOutcome>(mail => mail.WorkspaceId == workspaceId && !mail.IsSample),
            models.Observe<ReturnedAuctionMail>(mail => mail.WorkspaceId == workspaceId && !mail.IsSample),
            (workspaces, books, invoices, returns) => new OutcomeEvidence(workspaces.FirstOrDefault(), books.FirstOrDefault(), invoices, returns));

    internal static int MinimumOutcomes => Minimum;

    static ISubject<AuctionOutcomeHistory> Observe(WorkspaceId workspaceId, OutcomeFilter filter, IReadModels models, TimeProvider clock) =>
        workspaceId is null || workspaceId == WorkspaceId.NotSet
            ? new BehaviorSubject<AuctionOutcomeHistory>(new(Days, Minimum, []))
            : Observable.CombineLatest(
                models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId),
                models.Observe<JournalatorLogBook>(book => book.Id == workspaceId),
                models.Observe<AuctionMailOutcome>(mail => mail.WorkspaceId == workspaceId && !mail.IsSample),
                models.Observe<ReturnedAuctionMail>(mail => mail.WorkspaceId == workspaceId && !mail.IsSample),
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (workspaces, books, invoices, returns, _) => Summarize(
                    new(workspaces.FirstOrDefault(), books.FirstOrDefault(), invoices, returns), filter, clock.GetUtcNow().AddDays(-Days), clock.GetUtcNow()))
                .Scan((previous, current) => previous.Rows.SequenceEqual(current.Rows) ? previous : current)
                .DistinctUntilChanged()
                .AsLiveQuery();

    internal static AuctionOutcomeHistory Summarize(OutcomeEvidence evidence, OutcomeFilter filter, DateTimeOffset from, DateTimeOffset now)
    {
        if (evidence.Workspace is not { IsDeleted: false, IsDemo: false } workspace) return new(Days, Minimum, []);

        var members = workspace.CharacterIds.ToHashSet();
        var logs = (evidence.Book?.Logs ?? []).Where(log => members.Contains(log.CharacterId.Value)).ToArray();
        var invoices = evidence.Invoices.Where(row => members.Contains(row.CharacterId.Value)).ToArray();
        var returns = evidence.Returns.Where(row => members.Contains(row.CharacterId.Value)).ToArray();
        var names = ResolveNames(logs, invoices, returns);
        bool InWindow(DateTimeOffset at) => at >= from && at <= now;
        var journal = JournalatorObservations(logs).Where(row => InWindow(row.At)).ToArray();
        var sold = invoices.Where(row => row.Kind == AuctionMailKind.Sale && !row.IsPending && InWindow(row.ObservedAt))
            .Select(row => new Observation(row.CharacterId, row.Kind, row.ItemName, row.ItemId, row.ObservedAt, false));
        var unsold = returns.Where(row => InWindow(row.ObservedAt))
            .Select(row => new Observation(row.CharacterId, row.Kind, row.ItemName, row.ItemId, row.ObservedAt, false))
            .ToArray();
        var rows = PreferJournalator(journal, sold, unsold)
            .Where(row => filter.CharacterId is null || row.CharacterId == filter.CharacterId)
            .Select(row => (Item: Identify(row, names), Row: row))
            .Where(entry => filter.ItemId is null || entry.Item.Id == filter.ItemId)
            .GroupBy(entry => entry.Item, entry => entry.Row)
            .Select(group => Count(group.Key, group))
            .OrderByDescending(row => row.SampleSize).ThenBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.Key, StringComparer.Ordinal);
        return new(Days, Minimum, [.. rows]);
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
        .Select(row => new Observation(log.CharacterId, JournalatorKind(row.Kind), row.ItemName, row.ItemId, row.At, true)));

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
            .Concat(invoices.Select(row => (row.ItemName, row.ItemId)))
            .Concat(returns.Select(row => (row.ItemName, row.ItemId))));

    static Dictionary<string, int> IdsByName(IEnumerable<(string? ItemName, int? ItemId)> rows) => rows
        .Where(row => row.ItemId is not null && !string.IsNullOrWhiteSpace(row.ItemName))
        .GroupBy(row => NameKey(row.ItemName))
        .Select(group => (group.Key, Ids: group.Select(row => row.ItemId!.Value).Distinct().Take(2).ToArray()))
        .Where(group => group.Ids.Length == 1)
        .ToDictionary(group => group.Key, group => group.Ids[0]);

    static string NameKey(string? name) => name?.Trim().ToUpperInvariant() ?? string.Empty;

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

    sealed record Observation(CharacterId CharacterId, AuctionMailKind Kind, string? ItemName, int? ItemId, DateTimeOffset At, bool IsJournalator);

    readonly record struct ItemIdentity(int? Id, string Name)
    {
        internal string Key => Id is { } id ? $"id:{id.ToString(CultureInfo.InvariantCulture)}" : $"name:{Name}";
    }
}

/// <summary>
/// Observed auction outcomes inside a range of local dates (the Recap period). It is built from the same sources and
/// the same per-character source choice as <see cref="AuctionOutcomeHistory"/>. A demo workspace holds no outcome
/// history, so its range is empty and says so rather than showing figures.
/// </summary>
[ReadModel]
public record AuctionOutcomePeriod(int MinimumOutcomes, ObservedItemOutcomes[] Rows, bool IsDemo, string? InputError = null)
{
    public static ISubject<AuctionOutcomePeriod> AuctionOutcomesInPeriod(
        WorkspaceId workspaceId, string startDate, string endDate, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        var minimum = AuctionOutcomeHistory.MinimumOutcomes;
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
        return AuctionOutcomeHistory.ObserveEvidence(workspaceId, models)
            .Select(evidence =>
            {
                var now = clock.GetUtcNow();
                var summary = AuctionOutcomeHistory.Summarize(evidence, new(null, null), from, to < now ? to : now);
                return new AuctionOutcomePeriod(minimum, summary.Rows, evidence.Workspace?.IsDemo ?? false);
            })
            .AsLiveQuery();
    }

    static bool TryDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
