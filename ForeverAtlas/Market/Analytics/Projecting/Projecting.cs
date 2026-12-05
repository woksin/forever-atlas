using Cratis.Chronicle.Reactors;

namespace ForeverAtlas.Market.Analytics.Projecting;

/// <summary>
/// Projects observed market snapshots into the analytical store. The events stay in Chronicle unchanged; this only derives rows from them.
/// A replay re-reads every event, and the store skips what a prune already aggregated.
/// </summary>
[Reactor("project-market-analytics")]
public class MarketAnalyticsProjector(MarketAnalyticsStore store) : IReactor
{
    public Task Observed(MarketSnapshotsObserved observed, EventContext context) => store.Record(observed, CancellationToken.None);
}
