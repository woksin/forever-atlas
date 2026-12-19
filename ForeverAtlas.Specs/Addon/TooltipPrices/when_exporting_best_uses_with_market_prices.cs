// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.TooltipPrices;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Addon.TooltipPrices;

public class when_exporting_best_uses_with_market_prices : Specification
{
    const int HeldMaterial = 310001;
    const int NotHeldMaterial = 310002;
    const int HeldWithoutOwnOutput = 310003;
    const int HeldWithoutSaleReference = 310004;
    const int CraftedItem = 410001;
    const int ForeignOutput = 410002;
    const string RecipeName = "Elixir \"of\" [Insight]";
    readonly DateTimeOffset _now = new(2031, 6, 1, 0, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    readonly MarketKey _market = new("eu-pve-alliance");
    readonly InMemoryReadModels _models = new();
    AccountSnapshot _snapshot = null!;
    Dictionary<int, JsonElement> _prices = null!;

    void Establish()
    {
        var character = new CharacterDetail(_character, _workspace, "Juniper", "Mage", "Human", 10, "Alliance", "EU", "PvE", _now, false, []);
        _snapshot = new([character], [], [Hold(HeldMaterial), Hold(HeldWithoutOwnOutput), Hold(HeldWithoutSaleReference)], _now);
        _models.SetRows(new WatchlistEntry(new(Guid.NewGuid()), _workspace, _market, NotHeldMaterial, null, null, _now));
        _models.SetRows(Recipe(HeldMaterial, CraftedItem), Recipe(NotHeldMaterial, CraftedItem),
            Recipe(HeldWithoutOwnOutput, ForeignOutput), Recipe(HeldWithoutSaleReference, CraftedItem));
        _models.SetRows(Scan(_workspace, HeldMaterial, 20000), Scan(_workspace, NotHeldMaterial, 20000),
            Scan(_workspace, HeldWithoutOwnOutput, 20000), Scan(_workspace, HeldWithoutSaleReference, 20000, scans: 1),
            Scan(_workspace, CraftedItem, 90000), Scan(WorkspaceId.New(), ForeignOutput, 90000),
            Scan(_workspace, ForeignOutput, 90000, provider: "third-party"));
    }

    async Task Because()
    {
        var rows = await new TooltipPriceRows(_models, _workspace, _market).Load(_snapshot, _now, default);
        var wire = JsonSerializer.SerializeToElement(rows, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        _prices = wire.EnumerateArray().ToDictionary(row => row.GetProperty("itemId").GetInt32());
    }

    [Fact] void should_export_only_the_top_craft_with_its_gain_per_held_unit() =>
        _prices[HeldMaterial].GetProperty("bestUse").Deserialize<TooltipBestUse>(new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .ShouldEqual(new TooltipBestUse("craft", RecipeName, 25000));

    [Fact] void should_leave_a_non_held_item_as_a_price_only_row() =>
        _prices[NotHeldMaterial].TryGetProperty("bestUse", out _).ShouldBeFalse();

    [Fact] void should_not_use_another_workspace_or_third_party_to_value_crafting() =>
        _prices[HeldWithoutOwnOutput].GetProperty("bestUse").GetProperty("kind").GetString().ShouldEqual("sell");

    [Fact] void should_omit_craft_without_a_sale_reference_for_the_held_item() =>
        _prices[HeldWithoutSaleReference].TryGetProperty("bestUse", out _).ShouldBeFalse();

    Holding Hold(int itemId) => new(_character, "Juniper", "Alliance", itemId, InventoryLocation.Bags, 9, 1,
        "observed", SectionCompleteness.Complete, _now);

    KnownRecipeObservation Recipe(int reagent, int product) => new(Guid.NewGuid(), _workspace, _character, "forever-atlas-addon",
        "Alchemy", "Alchemy", 100, 300, _now, new(reagent, RecipeName, product, 1, 1, null, [new(reagent, 2, null)], null));

    WorkspaceItemScan Scan(WorkspaceId workspace, int item, long copper, int scans = 3, string provider = "auctionator-scan") =>
        new(WorkspaceScanItemId.For(workspace, _market, item), workspace, _market, item,
            [new(provider, false, _market.Value, "1", FactTypes.Observed, _now, _now.AddDays(1 - scans), _now, copper, copper, 10,
                [.. Enumerable.Range(1 - scans, scans).Select(day => new PricePoint(_now.AddDays(day), copper, copper))])]);
}
