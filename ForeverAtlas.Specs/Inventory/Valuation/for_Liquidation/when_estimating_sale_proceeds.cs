using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.ItemCatalog.VendorFloor;
using ForeverAtlas.Inventory.Valuation.Liquidation;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Inventory.Valuation.for_Liquidation;

public class when_estimating_sale_proceeds
{
    const int Item = SyntheticCatalog.SilkCloth;
    static readonly DateTimeOffset _now = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
    static readonly MarketKey _market = MarketKey.For("EU", "PvE", "Alliance");
    readonly InMemoryReadModels _models = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();

    [Theory]
    [InlineData(false, 200_000L)]
    [InlineData(true, 1_050_000L)]
    async Task should_show_vendor_to_auction_proceeds_after_the_cut(bool hasSellThrough, long expectedLow)
    {
        Stock(new(Item, "bags", 20));
        var pricedAt = _now.AddDays(-2);
        Scan(_workspace, Item, 100_000, pricedAt);
        Floor(Item, 10_000);
        if (hasSellThrough) TenObservedOutcomes(pricedAt);

        var estimate = await Estimate();

        (estimate.LowCopper, estimate.HighCopper, estimate.PricedItems, estimate.OldestPriceAt)
            .ShouldEqual(((long?)expectedLow, (long?)1_900_000, 1, (DateTimeOffset?)pricedAt));
    }

    [Theory]
    [InlineData(ItemBinding.Account)]
    [InlineData(ItemBinding.Soulbound)]
    async Task should_count_non_tradeable_copies_as_excluded(ItemBinding binding)
    {
        Stock(new ObservedItem(Item, "bags", 20, Binding: binding).WithBindingRestriction());
        Scan(_workspace, Item, 100_000, _now);
        Floor(Item, 10_000);

        var estimate = await Estimate();

        (estimate.ExcludedItems, estimate.PricedItems, estimate.UnpricedItems, estimate.HighCopper)
            .ShouldEqual((1, 0, 0, (long?)null));
    }

    [Fact]
    async Task should_leave_stock_unpriced_when_only_other_workspaces_have_a_scan()
    {
        Stock(new(Item, "bags", 20));
        var other = WorkspaceId.New();
        var otherCharacter = CharacterId.New();
        _models.SetRows(Character(_workspace, _character, new(Item, "bags", 20)), Character(other, otherCharacter, new(Item + 1, "bags", 50)));
        Scan(other, Item, 100_000, _now);
        var shared = MarketItemId.For(_market, Item);
        _models.SetInstance(shared.Value, new ItemSourceObservations(shared, _market, Item, [Source(100_000, _now, false)]));

        var estimate = await Estimate();

        (estimate.UnpricedItems, estimate.LowCopper, estimate.HighCopper).ShouldEqual((1, (long?)null, (long?)null));
        var foreignCharacter = await LiquidationEstimate.LiquidationForWorkspace(_workspace, otherCharacter, _market, _models,
            new FakeTimeProvider(_now), new ObservedVendorPriceLookup(_models));
        foreignCharacter.ShouldBeNull();
    }

    [Fact]
    async Task should_identify_a_demo_estimate()
    {
        Stock(new(Item, "bags", 20), isDemo: true);
        var market = FixtureMarketProvider.AllianceMarketKey;
        var shared = MarketItemId.For(market, Item);
        _models.SetInstance(shared.Value, new ItemSourceObservations(shared, market, Item, [Source(100_000, _now, true)]));

        var estimate = await Estimate(market);

        (estimate.IsDemo, estimate.PricedItems).ShouldEqual((true, 1));
    }

    async Task<LiquidationEstimate> Estimate(MarketKey? market = null) =>
        (await LiquidationEstimate.LiquidationForWorkspace(_workspace, null, market ?? _market, _models,
            new FakeTimeProvider(_now), new ObservedVendorPriceLookup(_models)))!;

    void TenObservedOutcomes(DateTimeOffset listedAt)
    {
        var rows = Enumerable.Range(1, 10).SelectMany(quantity => new JournalatorLogRow[]
        {
            new(Guid.NewGuid(), JournalatorRowKind.AuctionPosted, listedAt, "Silk Cloth", Item, quantity, BuyoutCopper: quantity * 100_000L),
            new(Guid.NewGuid(), quantity <= 5 ? JournalatorRowKind.AuctionSale : JournalatorRowKind.AuctionExpired,
                listedAt.AddHours(24), "Silk Cloth", Item, quantity, GrossCopper: quantity * 100_000L),
        });
        _models.SetRows(new JournalatorLogBook(_workspace, [new("juniper", _character, "journalator", [.. rows])]));
    }

    void Stock(ObservedItem item, bool isDemo = false)
    {
        var workspace = new WorkspaceContents(_workspace, false, [_character.Value], [], isDemo);
        _models.SetInstance(_workspace.Value, workspace);
        _models.SetRows(workspace);
        _models.SetRows(Character(_workspace, _character, item, isDemo));
    }

    static CharacterDetail Character(WorkspaceId workspace, CharacterId character, ObservedItem item, bool isDemo = false) =>
        new(character, workspace, "Juniper", null, null, null, "Alliance", "EU", "PvE", _now, isDemo, [],
            Bags: new(SectionCompleteness.Complete, _now, [item]));

    void Scan(WorkspaceId workspace, int item, long ask, DateTimeOffset at)
    {
        var key = WorkspaceScanItemId.For(workspace, _market, item);
        _models.SetInstance(key.Value, new WorkspaceItemScan(key, workspace, _market, item, [Source(ask, at, false)]));
    }

    void Floor(int item, long floor)
    {
        var key = ItemInfoId.For(_workspace, item);
        _models.SetInstance(key.Value, new ItemInfo(key, _workspace, new ItemInfoObservation(item, _now, "Silk Cloth", VendorSellCopper: floor)));
    }

    static AuctionSourceObservation Source(long ask, DateTimeOffset at, bool fixture) =>
        new(new(fixture ? FixtureMarketProvider.Id : "auctionator-scan"), fixture, "board", "1", fixture ? FactTypes.Fixture : FactTypes.Observed,
            at, at.AddDays(-2), at, ask, ask, null, [new(at.AddDays(-2), ask, ask), new(at.AddDays(-1), ask, ask), new(at, ask, ask)]);
}
