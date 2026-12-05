using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.LootLog.Listing;

public record LootWindowId(Guid Value) : EventSourceId<Guid>(Value)
{
    internal static LootWindowId For(WorkspaceId workspaceId, string recordId) => new(ObservationIdentifier.For("loot-window", workspaceId, recordId));
}

[EventType("loot-window-observed")]
public record LootWindowObserved(WorkspaceId WorkspaceId, LootWindowObservation Observation, LootLogProvenance Provenance);

public record LootLogProvenance(ImportBatchId BatchId, SourceName Source, SourceVersion AddonVersion, GameBuild GameBuild);

[ReadModel]
public record LootWindow(LootWindowId Id, WorkspaceId WorkspaceId, LootWindowObservation Observation, LootLogProvenance Provenance)
{
    public static LootWindow Reduce(LootWindowObserved observed, LootWindow? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Observation, observed.Provenance);

    public static LootWindow? Reduce(WorkspaceItemRemoved removed, LootWindow? current) => null;

    public static ISubject<IEnumerable<ObservedItemSource>> ItemSources(WorkspaceId workspaceId, int itemId, IReadModels models) =>
        models.Observe<LootWindow>(window => window.WorkspaceId == workspaceId)
            .Select(windows => LootLogSummary.ForItem(windows, itemId)).AsLiveQuery();

    public static ISubject<IEnumerable<ZoneLootItem>> ItemsObservedInZone(WorkspaceId workspaceId, int mapId, IReadModels models) =>
        models.Observe<LootWindow>(window => window.WorkspaceId == workspaceId)
            .Select(windows => LootLogSummary.ForZone(windows, mapId)).AsLiveQuery();

    public static ISubject<IEnumerable<LootLogEntryPage>> LootLogEntries(
        WorkspaceId workspaceId, int? itemId, int? mapId, string? sourceType, int? sourceId, int offset, IReadModels models)
    {
        var filter = new LootLogFilter(itemId, mapId, sourceType, sourceId);
        return models.Observe<LootWindow>(window => window.WorkspaceId == workspaceId)
            .Select(windows => LootLogSummary.Page(windows, filter, offset)).AsLiveQuery();
    }
}

public record ObservedItemSource(string? SourceType, int? SourceId, string? SourceName, int? MapId, int TimesLooted, long Quantity,
    int WindowsObserved, int SampleWindows, int SampleDrops, double? ObservedRate);

public record ZoneLootItem(int ItemId, int TimesLooted, long Quantity);

public record LootLogEntryPage(int MatchingWindows, LootWindow[] Windows);

static class LootLogSummary
{
    internal static IEnumerable<ObservedItemSource> ForItem(IEnumerable<LootWindow> windows, int itemId) => windows
        .SelectMany(window => window.Observation.Sources.Select(source => new SourceSample(window.Observation, source)))
        .GroupBy(row => (row.Source.SourceType, row.Source.SourceId, row.Window.MapId))
        .Select(rows => ForSource(rows, itemId))
        .Where(source => source.TimesLooted > 0)
        .OrderByDescending(source => source.TimesLooted).ThenBy(source => source.SourceType, StringComparer.Ordinal)
        .ThenBy(source => source.SourceId).ThenBy(source => source.MapId).ToArray();

    static ObservedItemSource ForSource(IGrouping<(string? SourceType, int? SourceId, int? MapId), SourceSample> rows, int itemId)
    {
        // One hit per source and window; stack size is counted separately.
        var matching = rows.Where(row => row.Source.Items.Any(item => item.ItemId == itemId)).ToArray();
        var name = rows.Where(row => row.Source.SourceName is not null).OrderByDescending(row => row.Window.ObservedAt)
            .ThenBy(row => row.Window.RecordId, StringComparer.Ordinal).FirstOrDefault()?.Source.SourceName;
        var sampleWindows = rows.Key.SourceId.HasValue ? rows.Count(row => row.Window.IsRateSample) : 0;
        var sampleDrops = sampleWindows == 0 ? 0 : matching.Count(row => row.Window.IsRateSample);
        var quantity = matching.Sum(row => row.Source.Items.Where(item => item.ItemId == itemId).Sum(item => (long)item.Quantity));
        return new(rows.Key.SourceType, rows.Key.SourceId, name, rows.Key.MapId, matching.Length, quantity, rows.Count(),
            sampleWindows, sampleDrops, sampleWindows == 0 ? null : (double)sampleDrops / sampleWindows);
    }

    internal static IEnumerable<ZoneLootItem> ForZone(IEnumerable<LootWindow> windows, int mapId) => windows
        .Where(window => window.Observation.MapId == mapId)
        .SelectMany(window => window.Observation.Sources.SelectMany(source => source.Items).GroupBy(item => item.ItemId)
            .Select(items => new ZoneLootItem(items.Key, 1, items.Sum(item => (long)item.Quantity))))
        .GroupBy(item => item.ItemId)
        .Select(items => new ZoneLootItem(items.Key, items.Count(), items.Sum(item => item.Quantity)))
        .OrderByDescending(item => item.TimesLooted).ThenBy(item => item.ItemId).ToArray();

    internal static IEnumerable<LootLogEntryPage> Page(IEnumerable<LootWindow> windows, LootLogFilter filter, int offset)
    {
        var matching = windows.Where(window => filter.Matches(window.Observation)).ToArray();
        return [new(matching.Length, matching.OrderByDescending(window => window.Observation.ObservedAt)
            .ThenBy(window => window.Id.Value).Skip(Math.Max(0, offset)).Take(30).ToArray())];
    }

    sealed record SourceSample(LootWindowObservation Window, LootSourceObservation Source);
}

sealed record LootLogFilter(int? ItemId, int? MapId, string? SourceType, int? SourceId)
{
    internal bool Matches(LootWindowObservation window) => (MapId is null || window.MapId == MapId) && window.Sources.Any(MatchesSource);

    bool MatchesSource(LootSourceObservation source) => (string.IsNullOrEmpty(SourceType) || source.SourceType == SourceType) &&
        (SourceId is null || source.SourceId == SourceId) && (ItemId is null || source.Items.Any(item => item.ItemId == ItemId));
}
