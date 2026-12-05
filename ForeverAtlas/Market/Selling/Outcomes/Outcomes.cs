using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Selling.Outcomes;

public record ObservedItemOutcomes(
    string Key, int? ItemId, string? ItemName, int Sold, int Expired, int Cancelled, int SampleSize,
    decimal SellThrough, decimal? ExpiryEstimate);

/// <summary>Observed Journalator outcomes, not a count of every listing or a prediction at a particular price.</summary>
[ReadModel]
public record AuctionOutcomeHistory(int WindowDays, int MinimumOutcomes, ObservedItemOutcomes[] Rows)
{
    const int Days = 30;
    const int Minimum = 10;
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    public static ISubject<AuctionOutcomeHistory> AuctionOutcomesInWorkspace(
        WorkspaceId workspaceId, CharacterId? characterId, int? itemId, IReadModels models, TimeProvider clock) =>
        Observe(workspaceId, new(characterId, itemId), models, clock);

    static ISubject<AuctionOutcomeHistory> Observe(WorkspaceId workspaceId, OutcomeFilter filter, IReadModels models, TimeProvider clock) =>
        workspaceId is null || workspaceId == WorkspaceId.NotSet
            ? new BehaviorSubject<AuctionOutcomeHistory>(new(Days, Minimum, []))
            : Observable.CombineLatest(
                models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId),
                models.Observe<JournalatorLogBook>(book => book.Id == workspaceId),
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (workspaces, books, _) => Summarize(workspaces.FirstOrDefault(), books.FirstOrDefault(), filter, clock.GetUtcNow()))
                .Scan((previous, current) => previous.Rows.SequenceEqual(current.Rows) ? previous : current)
                .DistinctUntilChanged()
                .AsLiveQuery();

    static AuctionOutcomeHistory Summarize(
        WorkspaceContents? workspace, JournalatorLogBook? book, OutcomeFilter filter, DateTimeOffset now)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || book is null) return new(Days, Minimum, []);

        var members = workspace.CharacterIds.ToHashSet();
        var logs = book.Logs.Where(log => members.Contains(log.CharacterId.Value)).ToArray();
        // Posting and purchase rows can identify a name, but never contribute an outcome.
        var names = IdsByName(logs.SelectMany(log => log.Rows));
        var from = now.AddDays(-Days);
        var rows = logs.Where(log => filter.CharacterId is null || log.CharacterId == filter.CharacterId)
            .SelectMany(log => log.Rows)
            .Where(row => row.At >= from && row.At <= now && IsOutcome(row.Kind))
            .Select(row => (Item: Identify(row, names), Row: row))
            .Where(entry => filter.ItemId is null || entry.Item.Id == filter.ItemId)
            .GroupBy(entry => entry.Item, entry => entry.Row)
            .Select(group => Count(group.Key, group))
            .OrderByDescending(row => row.SampleSize).ThenBy(row => row.ItemName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.Key, StringComparer.Ordinal);
        return new(Days, Minimum, [.. rows]);
    }

    static bool IsOutcome(JournalatorRowKind kind) => kind is
        JournalatorRowKind.AuctionSale or JournalatorRowKind.AuctionExpired or JournalatorRowKind.AuctionCancelled;

    static Dictionary<string, int> IdsByName(IEnumerable<JournalatorLogRow> rows) => rows
        .Where(row => row.ItemId is not null && !string.IsNullOrWhiteSpace(row.ItemName))
        .GroupBy(row => NameKey(row.ItemName))
        .Select(group => (group.Key, Ids: group.Select(row => row.ItemId!.Value).Distinct().Take(2).ToArray()))
        .Where(group => group.Ids.Length == 1)
        .ToDictionary(group => group.Key, group => group.Ids[0]);

    static string NameKey(string? name) => name?.Trim().ToUpperInvariant() ?? string.Empty;

    static ItemIdentity Identify(JournalatorLogRow row, IReadOnlyDictionary<string, int> names)
    {
        var name = NameKey(row.ItemName);
        var id = row.ItemId ?? (names.TryGetValue(name, out var resolved) ? resolved : (int?)null);
        return id is not null ? new(id, string.Empty) : new(null, name);
    }

    static ObservedItemOutcomes Count(ItemIdentity item, IEnumerable<JournalatorLogRow> rows)
    {
        var counts = rows.CountBy(row => row.Kind).ToDictionary(pair => pair.Key, pair => pair.Value);
        var sold = counts.GetValueOrDefault(JournalatorRowKind.AuctionSale);
        var expired = counts.GetValueOrDefault(JournalatorRowKind.AuctionExpired);
        var cancelled = counts.GetValueOrDefault(JournalatorRowKind.AuctionCancelled);
        var sampleSize = sold + expired + cancelled;
        var name = rows.Where(row => !string.IsNullOrWhiteSpace(row.ItemName)).MaxBy(row => row.At)?.ItemName;
        return new(item.Key, item.Id, name, sold, expired, cancelled, sampleSize, (decimal)sold / sampleSize,
            sampleSize >= Minimum && item.Id is not null ? (decimal)expired / sampleSize : null);
    }

    readonly record struct OutcomeFilter(CharacterId? CharacterId, int? ItemId);

    readonly record struct ItemIdentity(int? Id, string Name)
    {
        internal string Key => Id is { } id ? $"id:{id.ToString(CultureInfo.InvariantCulture)}" : $"name:{Name}";
    }
}
