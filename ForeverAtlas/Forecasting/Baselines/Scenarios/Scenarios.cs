using System.Globalization;
using ForeverAtlas.Agenda.Resets;
using ForeverAtlas.Agenda.Resets.Upcoming;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Forecasting.Baselines.Scenarios;

public record CalendarWhatIf(string Kind, string Label, DateTimeOffset At, long LowCopper, long HighCopper);

public record AnalogWhatIf(double LowReturn, double HighReturn, string[] Peers, int ClassId, int SubclassId, int ItemLevelFrom, int ItemLevelTo);

/// <summary>Calendar and analog scenarios are computed on read and never become model estimates.</summary>
[ReadModel]
public record ForecastScenarioView(ForecastSeriesKey Market, PriceItemKey Item, ForecastHorizon Horizon, WorkspaceId WorkspaceId,
    bool IsColdStart, AnalogWhatIf? Analog, CalendarWhatIf[] Calendar)
{
    const int MaxPeers = 12;
    const int MinimumPeers = 3;
    const int ItemLevelBand = 10;

    record Sample(ForecastSeriesKey Market, ForecastHorizon Horizon, DateTimeOffset AsOf);

    record PeerRange(string Name, double Low, double High);

    public static async Task<ForecastScenarioView?> ScenariosForItem(
        WorkspaceId workspaceId, ForecastSeriesKey market, PriceItemKey item, ForecastHorizon horizon,
        IPriceHistorySource prices, IReadModels models, TimeProvider clock)
    {
        if (!Enum.IsDefined(horizon) || workspaceId is null || item is null || market is null) return null;
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value);
        if (workspace is not { IsDeleted: false, IsDemo: false }) return null;
        if (ForecastMarkers.ObservedScope(market) is not { } scope) return null;

        var sample = new Sample(market, horizon, clock.GetUtcNow());
        var history = await ReadHistory(prices, sample, item);
        var points = ForecastEngine.Points(history?.Observations ?? []);
        var reason = ForecastEngine.Open(points, [], sample.AsOf, horizon, out var window);
        var coldStart = reason is ForecastUnavailableReason.NoObservations or ForecastUnavailableReason.InsufficientHistory;
        var analog = coldStart ? await ComparePeers(workspaceId, item, sample, prices, models) : null;
        var calendar = window is not null ? CalendarWhatIfs(scope.Region, workspace, window, clock) : [];
        return new(market, item, horizon, workspaceId, coldStart, analog, calendar);
    }

    static async Task<AnalogWhatIf?> ComparePeers(WorkspaceId workspaceId, PriceItemKey item, Sample sample,
        IPriceHistorySource prices, IReadModels models)
    {
        var id = ItemId(item);
        if (id == 0) return null;
        var target = (await models.GetInstanceById<ItemInfo>(ItemInfoId.For(workspaceId, id).Value))?.Observation;
        if (target is not { ClassId: { } itemClass, SubclassId: { } subclass, ItemLevel: { } level } || target.ObservedAt > sample.AsOf) return null;

        var catalog = await models.Current<ItemInfo>(row => row.WorkspaceId == workspaceId);
        var similar = NearestPeers(catalog, target, level, sample.AsOf);
        if (similar.Length < MinimumPeers) return null;

        var ranges = new List<PeerRange>();
        foreach (var peer in similar)
        {
            if (await RangeForPeer(prices, sample, peer.ItemId) is { } range) ranges.Add(range);
        }

        var bandStart = level / ItemLevelBand * ItemLevelBand;
        return ranges.Count < MinimumPeers ? null : new(Math.Exp(ranges.Min(range => range.Low)) - 1,
            Math.Exp(ranges.Max(range => range.High)) - 1, [.. ranges.Select(range => range.Name)],
            itemClass, subclass, bandStart, (int)Math.Min(int.MaxValue, (long)bandStart + ItemLevelBand - 1));
    }

    static ItemInfoObservation[] NearestPeers(IEnumerable<ItemInfo> catalog, ItemInfoObservation target, int level, DateTimeOffset cutoff) =>
        catalog.Select(row => row.Observation).Where(row => row.ItemId != target.ItemId && row.ObservedAt <= cutoff &&
            row.ClassId == target.ClassId && row.SubclassId == target.SubclassId && row.ItemLevel / ItemLevelBand == level / ItemLevelBand)
            .OrderBy(row => Math.Abs((long)row.ItemLevel!.Value - level)).ThenBy(row => row.ItemId).Take(MaxPeers).ToArray();

    static async Task<PeerRange?> RangeForPeer(IPriceHistorySource prices, Sample sample, int itemId)
    {
        var evidence = await ReadHistory(prices, sample, KeyFor(itemId));
        if (evidence is null || evidence.IsFixture) return null;
        ForecastEngine.Open(ForecastEngine.Points(evidence.Observations), [], sample.AsOf, sample.Horizon, out var window);
        return window is null ? null : new(evidence.ItemName, Statistics.QuantileOfSorted(window.HorizonLogReturns, 0.1),
            Statistics.QuantileOfSorted(window.HorizonLogReturns, 0.9));
    }

    static Task<PriceHistory?> ReadHistory(IPriceHistorySource prices, Sample sample, PriceItemKey item) =>
        prices.GetHistory(new(sample.Market, item), sample.AsOf - ForecastEngine.DataWindow, sample.AsOf, CancellationToken.None);

    static int ItemId(PriceItemKey item)
    {
        if (item.Value is not { } key || !key.StartsWith("item:", StringComparison.Ordinal)) return 0;
        return int.TryParse(key.AsSpan(5), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && KeyFor(id) == item ? id : 0;
    }

    static PriceItemKey KeyFor(int id) => new($"item:{id.ToString(CultureInfo.InvariantCulture)}");

    static CalendarWhatIf[] CalendarWhatIfs(string region, WorkspaceContents workspace, ForecastWindow window, TimeProvider clock)
    {
        var end = window.Cutoff + window.Horizon.Duration();
        // The Agenda schedule is explicitly an unverified fixture. Client sightings have no recorded market scope.
        var resets = RegionalReset.UpcomingResets(clock).Where(reset => string.Equals(reset.Region.Value, region, StringComparison.OrdinalIgnoreCase))
            .Select(reset => (Kind: reset.Cadence == ResetCadence.Weekly ? "weekly" : "daily", Label: "", At: reset.NextAt));
        var sightings = (workspace.ClientObservations?.Calendar ?? [])
            .Where(sighting => sighting.ObservedAt <= window.Cutoff && sighting.ReportedEndAt > window.Cutoff)
            .DistinctBy(sighting => (sighting.Kind, sighting.Title, sighting.ReportedEndAt))
            .Select(sighting => (sighting.Kind, Label: sighting.Title, At: (DateTimeOffset?)sighting.ReportedEndAt));
        var events = resets.Concat(sightings).Where(row => row.At > window.Cutoff && row.At <= end).OrderBy(row => row.At).Take(8).ToArray();
        if (events.Length == 0) return [];

        var estimate = new RollingMedian().Estimate(window) with { SpreadFactor = EventAwareMedian.UncertainSpreadFactor };
        var range = ForecastEngine.Range(window, estimate);
        return [.. events.Select(row => new CalendarWhatIf(row.Kind, row.Label, row.At!.Value, range.Q10, range.Q90))];
    }
}
