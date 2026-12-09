using System.Text.Json;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;

namespace ForeverAtlas.Market.Opportunities.Fixture;

/// <summary>Read-only replay of bundled synthetic vectors, separate from ingestion and the item catalog.</summary>
public sealed class OpportunityFixtureSource(IConfiguration configuration)
{
    internal const string EnabledSetting = "Market:Opportunities:EnableDemo";
    const string Resource = "ForeverAtlas.Market.Opportunities.Fixture.market-reset-fixtures.json";
    static readonly Lazy<FixtureFile> _vectors = new(Load);
    static readonly Lazy<FixtureBook[]> _books = new(BookSamples);

    internal bool Enabled => configuration.GetValue<bool>(EnabledSetting);

    internal SourceDescriptor Descriptor => new(
        "market-reset-fixture", "Market Reset fixture", "Bundled synthetic acceptance vectors", FactTypes.Fixture, "1",
        IsFixture: true, HasAdapter: true,
        [new(SourceCapabilities.AggregateDepth, true, "Divisible replay depth"), new(SourceCapabilities.ExecutableLots, true, "Whole-lot replay only")],
        new(Enabled, TermsStatuses.NotApplicable, null, "No third-party data", "None", "Fixed replay",
            "Embedded fixture only", "Forever Atlas synthetic data", "No live refresh"),
        "All values are synthetic. Does not validate any actual auction rules, liquidity or sales.");

    internal IReadOnlyList<FixtureBook> Books => Enabled ? _books.Value : [];

    internal FixtureCalibration? Calibration => Enabled ? _vectors.Value.CalibrationReplay : null;

    internal FixtureBook? Find(MarketKey marketKey, MarketItemId itemId) =>
        Books.SingleOrDefault(entry => entry.Book.Market == marketKey && entry.Book.Item == itemId);

    static FixtureFile Load()
    {
        using var stream = typeof(OpportunityFixtureSource).Assembly.GetManifestResourceStream(Resource)
            ?? throw new InvalidOperationException("Missing Market Reset acceptance fixture.");
        var vectors = JsonSerializer.Deserialize<FixtureFile>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (vectors is not { SchemaVersion: 1, PrefixBook.Market: "fixture.eu.pvp.horde", WholeLot: not null })
            throw new InvalidOperationException("Unsupported Market Reset fixture.");
        return vectors;
    }

    static FixtureBook[] BookSamples()
    {
        var vectors = _vectors.Value;
        var prefix = vectors.PrefixBook;
        var whole = vectors.WholeLot;
        var market = FixtureMarketProvider.HordeMarketKey;
        var prefixItem = Item(market, prefix.Item);
        var lotItem = Item(market, whole.Id);
        var replay = vectors.Replay;
        BookEvidence Evidence(string sample) => new("market-reset-fixture", $"market-reset-v1/{sample}", "synthetic-v1",
            replay.ObservedAt, replay.ObservedAt, replay.ValidUntil);

        var divisibleBook = new RawOrderBook(market, prefixItem, Evidence(prefix.Item),
            Enum.Parse<BookCoverage>(prefix.Coverage), Enum.Parse<LotExecutionMode>(prefix.ExecutionMode), true,
            prefix.Levels.Select(level => new PriceLevel(level.UnitCopper, level.Quantity)).ToArray(), null,
            DivisibleOwnershipVerified: true).Normalize();
        var lotBook = new RawOrderBook(market, lotItem, Evidence(whole.Id), BookCoverage.Complete, LotExecutionMode.WholeLotOnly,
            true, null, whole.Lots.Select(lot => new AuctionLot(lot.Id, lotItem, lot.Quantity, lot.TotalBuyoutCopper, false)).ToArray()).Normalize();

        var assumptions = vectors.Scenario;
        return
        [
            new(prefix.Item, divisibleBook, replay.AsOf, AcquisitionStrategy.PriceGapScenario, replay.PrefixTiers,
                replay.HorizonHours, replay.CashCapCopper, assumptions.TargetCopper, assumptions.FallbackGrossCopper,
                assumptions.FeeBasisPoints, assumptions.LostDepositCopper, assumptions.OpenDepositCopper,
                replay.BaseTargetUnits, replay.OptimisticTargetUnits),
            new(whole.Id, lotBook, replay.AsOf, AcquisitionStrategy.FixedQuantity, whole.NeededUnits, replay.HorizonHours,
                replay.CashCapCopper, replay.LotTargetCopper, replay.LotFallbackCopper, assumptions.FeeBasisPoints,
                assumptions.LostDepositCopper, assumptions.OpenDepositCopper, replay.LotBaseUnits, whole.NeededUnits)
        ];
    }

    static MarketItemId Item(MarketKey market, string fixtureItem) =>
        new(MarketIdentifier.For("opportunity-fixture", market.Value, fixtureItem));

    sealed record FixtureFile(int SchemaVersion, PrefixVector PrefixBook, ScenarioVector Scenario, WholeLotVector WholeLot,
        ReplayDefaults Replay, FixtureCalibration? CalibrationReplay);
    sealed record PrefixVector(string Market, string Item, string Coverage, string ExecutionMode, FixtureLevel[] Levels);
    sealed record FixtureLevel(long UnitCopper, long Quantity);
    sealed record WholeLotVector(string Id, int NeededUnits, FixtureLot[] Lots);
    sealed record FixtureLot(string Id, int Quantity, long TotalBuyoutCopper);
    sealed record ScenarioVector(long TargetCopper, long FallbackGrossCopper, int FeeBasisPoints, long LostDepositCopper, long OpenDepositCopper);
    sealed record ReplayDefaults(DateTimeOffset ObservedAt, DateTimeOffset AsOf, DateTimeOffset ValidUntil, int PrefixTiers,
        int HorizonHours, long CashCapCopper, int BaseTargetUnits, int OptimisticTargetUnits, long LotTargetCopper,
        long LotFallbackCopper, int LotBaseUnits);
}

internal sealed record FixtureCalibration(string Version, string Sample, DateTimeOffset Start, FixtureCalibrationBook[] Books);
internal sealed record FixtureCalibrationBook(int CheapUnits, int? PriorPositionUnitsSold, int RetrievalDelayMinutes = 0);

internal sealed record FixtureBook(string Sample, OrderBookObservation Book, DateTimeOffset AsOf, AcquisitionStrategy Strategy,
    int Amount, int HorizonHours, long CapCopper, long TargetCopper, long FallbackCopper, int FeeBasisPoints,
    long LostFeesCopper, long OpenDepositCopper, int BaseTargetUnits, int OptimisticTargetUnits);
