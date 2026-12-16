using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using ForeverAtlas.Market;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Progression.RaidPrep;
using ForeverAtlas.Progression.RaidPrep.BuyOrMake;
using ForeverAtlas.Specs.Infrastructure;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Progression.RaidPrep.BuyOrMake.for_RaidPrepComparison;

public class when_a_checklist_has_substitutions : Specification
{
    [Fact]
    public async Task should_compare_only_members_a_workspace_character_can_make()
    {
        var workspace = WorkspaceId.New();
        var now = DateTimeOffset.UnixEpoch.AddDays(1);
        var crafter = Character(workspace, "Ash");
        var stranger = Character(WorkspaceId.New(), "Fern");
        var assignment = new RaidPrepAssignment(new(Guid.NewGuid()), new(Guid.NewGuid()), "Prep", crafter.Id, null, null,
            [new(42, "Checklist item", 2)], [], []);
        var models = new InMemoryReadModels();
        models.SetRows(crafter, stranger);
        models.SetInstance(workspace.Value, new WorkspaceContents(workspace, false, [crafter.Id.Value], []));
        models.SetRows(Recipe(crafter, 17, SyntheticCatalog.CrimsonSilkVest), Recipe(stranger, 18, SyntheticCatalog.BlackMageweaveVest));
        models.SetRows(new CharacterRecipeVendorSightings(crafter.Id, workspace, new(1, SectionCompleteness.Partial, now, [])
        {
            Merchants = [new("Trader", "City", now, [new(SyntheticCatalog.FineThread, "Fine Thread", 150, 12, false) { BundleQuantity = 3 }])]
        }));
        models.SetInstance(workspace.Value, new RaidPrepBook(workspace, [], [assignment], false));
        models.SetInstance(workspace.Value, new ConsumableGroupBook(workspace,
            [new(new(Guid.NewGuid()), "Alternatives", [42, SyntheticCatalog.CrimsonSilkVest, SyntheticCatalog.BlackMageweaveVest])]));
        var market = MarketKey.For("EU", "PvE", "Alliance");
        var prices = new WorkspaceAsks(workspace, market, new Dictionary<int, ItemPriceQuote>
        {
            [SyntheticCatalog.CrimsonSilkVest] = new(SyntheticCatalog.CrimsonSilkVest, 2_000, null, null, now, "scan", false),
            [SyntheticCatalog.BoltOfSilk] = new(SyntheticCatalog.BoltOfSilk, 100, null, null, now, "scan", false)
        });

        var result = await RaidPrepComparison.CompareRaidPrepCosts(workspace, assignment.Id, null, null, models, TimeProvider.System, prices);

        var row = result!.Items.Single();
        (row.ItemId, row.Crafter, row.Quantity, row.BuyCopper, row.MakeCopper).ShouldEqual((SyntheticCatalog.CrimsonSilkVest, "Ash", 2L, (long?)4_000, (long?)1_100));
        var vendorPrice = row.Reagents.Single(reagent => reagent.ItemId == SyntheticCatalog.FineThread).Price!;
        (vendorPrice.Source, vendorPrice.VendorBundle).ShouldEqual(("Trader", (int?)3));

        var estimate = await RaidPrepComparison.CompareRaidPrepCosts(workspace, assignment.Id, row.ItemId, 3, models, TimeProvider.System, prices);
        (estimate!.Items.Single().BuyCopper, estimate.Items.Single().MakeCopper).ShouldEqual(((long?)6_000, (long?)1_500));

        CharacterDetail Character(WorkspaceId id, string name) =>
            new(CharacterId.New(), id, name, "Mage", "Human", 60, "Alliance", "EU", "PvE", now, false, []);

        KnownRecipeObservation Recipe(CharacterDetail character, int recipeId, int output) =>
            new(Guid.NewGuid(), character.WorkspaceId, character.Id, "scan", SyntheticCatalog.Tailoring, null, null, null, now,
                new(recipeId, "Vest", output, 1, 1, null, [new(SyntheticCatalog.BoltOfSilk, 4, null), new(SyntheticCatalog.FineThread, 2, null)], null));
    }

    sealed class WorkspaceAsks(WorkspaceId workspace, MarketKey market, IReadOnlyDictionary<int, ItemPriceQuote> asks) : IItemPriceLookup
    {
        public Task<IReadOnlyDictionary<int, ItemPriceQuote>> GetQuotes(string marketKey, IEnumerable<int> itemIds) =>
            Task.FromResult<IReadOnlyDictionary<int, ItemPriceQuote>>(new Dictionary<int, ItemPriceQuote>());

        public Task<IReadOnlyDictionary<int, ItemPriceQuote>> GetQuotes(string marketKey, IEnumerable<int> itemIds, WorkspaceId workspaceId) =>
            workspaceId == workspace && marketKey == market.Value
                ? Task.FromResult<IReadOnlyDictionary<int, ItemPriceQuote>>(itemIds.Where(asks.ContainsKey).ToDictionary(id => id, id => asks[id]))
                : GetQuotes(marketKey, itemIds);
    }
}
