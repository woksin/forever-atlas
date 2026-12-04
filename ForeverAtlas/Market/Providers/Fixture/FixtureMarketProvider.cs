namespace ForeverAtlas.Market.Providers.Fixture;

/// <summary>
/// Offline synthetic market source. It needs no network and makes the market screens usable without any third-party provider.
/// Every number it returns is invented and deterministic for a given item, market and time slot, so loading it twice changes no price.
/// </summary>
public class FixtureMarketProvider : IMarketDiscovery, IMarketSnapshots
{
    public const string Id = "fixture";
    public const string SchemaVersion = "fixture-1";

    /// <summary>Region, ruleset and houses of the fixture. The ruleset name cannot collide with a real ruleset.</summary>
    public const string Region = "EU";
    public const string Ruleset = "Demo";

    /// <summary>Hours between two fixture snapshots.</summary>
    public const int SnapshotIntervalHours = 2;

    /// <summary>Days of history the fixture returns.</summary>
    public const int HistoryDays = 8;

    public static readonly DiscoveredMarket AllianceMarket = new("fixture-alliance", new(Region, Ruleset, "Alliance"), "EU · Demo ruleset · Alliance");
    public static readonly DiscoveredMarket HordeMarket = new("fixture-horde", new(Region, Ruleset, "Horde"), "EU · Demo ruleset · Horde");

    /// <summary>Market key of the fixture's Alliance house: <c>eu/demo/alliance</c>.</summary>
    public static readonly MarketKey AllianceMarketKey = AllianceMarket.Scope.Key;

    /// <summary>Market key of the fixture's Horde house: <c>eu/demo/horde</c>.</summary>
    public static readonly MarketKey HordeMarketKey = HordeMarket.Scope.Key;

    static readonly IReadOnlyList<DiscoveredMarket> _markets = [AllianceMarket, HordeMarket];

    public SourceDescriptor Descriptor { get; } = new(
        Id,
        "Offline fixture (synthetic)",
        "Built into the application",
        FactTypes.Fixture,
        SchemaVersion,
        IsFixture: true,
        HasAdapter: true,
        [
            new(SourceCapabilities.MarketDiscovery, true, "Two synthetic houses in a demo ruleset."),
            new(SourceCapabilities.MarketSnapshots, true, "Snapshots every two hours with the current ask book."),
            new(SourceCapabilities.PriceHistory, true, "Eight days of synthetic history, with deliberate gaps and empty snapshots.")
        ],
        new(
            Enabled: true,
            TermsStatuses.NotApplicable,
            TermsReviewedOn: null,
            "None.",
            "None. Generated locally.",
            "Every two hours, generated when loaded.",
            "Kept until removed. Contains no third-party data.",
            "Forever Atlas synthetic data",
            "Load it again to extend the series to the current hour."),
        "Invented prices for demonstration. Not a statement about any real market. Item names and identifiers are illustrative.");

    public Task<ProviderResult<IReadOnlyList<DiscoveredMarket>>> DiscoverMarkets(DateTimeOffset now, CancellationToken cancellationToken) =>
        Task.FromResult(ProviderResult<IReadOnlyList<DiscoveredMarket>>.Success(_markets));

    public Task<ProviderResult<MarketBatch>> FetchSnapshots(DiscoveredMarket market, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var marketSeed = market.ProviderMarketKey == HordeMarket.ProviderMarketKey ? 2 : 1;
        var intervalSeconds = SnapshotIntervalHours * 3600L;
        var latestSlot = now.ToUnixTimeSeconds() / intervalSeconds;
        var slots = HistoryDays * 24 / SnapshotIntervalHours;

        var items = FixtureCatalog.Items.Select(item =>
        {
            var snapshots = new List<ObservedSnapshot>(slots + 1);
            for (var slot = latestSlot - slots; slot <= latestSlot; slot++)
            {
                var observedAt = DateTimeOffset.FromUnixTimeSeconds(slot * intervalSeconds);
                if (FixtureSeries.Snapshot(item, marketSeed, slot, observedAt, includeDepth: slot == latestSlot) is { } snapshot)
                {
                    snapshots.Add(snapshot);
                }
            }

            return new ItemSnapshots(item.ItemId, item.Name, item.Category, snapshots);
        }).ToArray();

        return Task.FromResult(ProviderResult<MarketBatch>.Success(new(market, now, SchemaVersion, items)));
    }
}
