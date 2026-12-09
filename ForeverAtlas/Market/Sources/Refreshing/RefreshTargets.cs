using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Sources.Health;

namespace ForeverAtlas.Market.Sources.Refreshing;

/// <summary>Limits a background retry to failed scopes unless the failure happened before discovery.</summary>
internal sealed record RefreshTargets(SourceDescriptor Source, IEnumerable<DiscoveredMarket> Markets, SourceHealth[] Missing)
{
    internal static RefreshTargets Select(SourceDescriptor source, IReadOnlyList<DiscoveredMarket> discovered, SourceHealth[] pending)
    {
        var pendingScopes = pending.Where(row => row.MarketKey != MarketKey.NotSet).ToDictionary(row => row.MarketKey);
        var discoveredKeys = discovered.Select(market => market.Scope.Key).ToHashSet();
        var missing = pendingScopes.Values.Where(row => !discoveredKeys.Contains(row.MarketKey)).ToArray();
        var discoverAll = pending.Length == 0 || pending.Any(row => row.MarketKey == MarketKey.NotSet);
        return new(source, discoverAll ? discovered : discovered.Where(market => pendingScopes.ContainsKey(market.Scope.Key)), missing);
    }
}
