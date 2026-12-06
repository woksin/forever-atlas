using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.Reservations;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Progression.Gear.GearSets.Importing;
using ForeverAtlas.Professions.Specializations.Demo;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Accounts.Import.Demo;

internal static class DemoInventory
{
    internal const int HealingDraught = 9951005;
    internal const int HealingTonic = 9951006;
    internal const string HealingDraughtName = "Sample healing draught";
    internal const string HealingTonicName = "Sample healing tonic";

    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace, ImportBatchId batch, DateTimeOffset now)
    {
        var tailor = CharacterId.For(workspace, Alias, Aster);
        yield return new(MailRoutingRuleId.New(), new MailRoutingRuleDefined(workspace, "Sample cloth to the tailor",
            MailRoutingMatch.ItemList, [SilkCloth, MageweaveCloth], null, tailor, 0, 0));
        yield return new(ItemReserveId.For(workspace, MageweaveCloth), new ItemReserveSet(workspace, MageweaveCloth, 5, "Sample tailoring stock"));
        yield return new(RestockProfileId.For(workspace, tailor), new RestockProfileSaved(workspace, tailor,
            [new(SilkCloth, "Silk Cloth", 60, "Sample workshop supplies"), new(BoltOfMageweave, "Bolt of Mageweave", 2, null),
             new(SilkenThread, "Silken Thread", 12, "Sample vendor run"), new(HealingDraught, HealingDraughtName, 10, null)]));
        yield return new(workspace, new ConsumableGroupSaved(workspace, new(new(Guid.NewGuid()), "Sample recovery supplies", [HealingDraught, HealingTonic])));
        yield return new(tailor, new RecipeVendorSightingsObserved(workspace, batch, SampleMerchants(now.AddHours(-2))));
        foreach (var observation in DemoSpecializations.Events(workspace, tailor, batch, now.AddHours(-2))) yield return observation;
        yield return new(tailor, new GearSetsObserved(workspace, GearSetAddon.ItemRack, now.AddHours(-2),
            [new("Sample expedition set", [new(5, Vest), new(16, Wand), new(17, null)])]));
    }

    static ExportedRecipeVendorSightings SampleMerchants(DateTimeOffset at) =>
        new(ExportedRecipeVendorSightings.CurrentVersion, SectionCompleteness.Partial, at, [DemoSpecializations.MerchantListing(at)])
        {
            Merchants =
            [
                new("Sample cloth merchant", "Sample capital district", at,
                    [new(SilkCloth, "Silk Cloth", 80, null, false) { BundleQuantity = 5 }]) { Position = new(1454, 0.51, 0.38) },
                new("Sample sewing merchant", "Sample Reach", at,
                    [new(SilkenThread, "Silken Thread", 40, null, false) { BundleQuantity = 1 }]),
                new("Sample supply merchant", "Sample Reach", at, [new(HealingTonic, HealingTonicName, 230, null, false) { BundleQuantity = 1 }])
            ]
        };
}
