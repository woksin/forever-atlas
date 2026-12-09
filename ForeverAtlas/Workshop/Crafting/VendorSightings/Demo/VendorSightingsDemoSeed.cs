using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Professions.Specializations.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Workshop.Crafting.VendorSightings.Demo;

/// <summary>The demo's sample recipe vendor sightings for the tailor.</summary>
public sealed class VendorSightingsDemoSeed : IDemoSeed
{
    public int Position => 140;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var tailor = context.Character(Aster);
        yield return new(tailor, new RecipeVendorSightingsObserved(context.Workspace, context.Batch, SampleMerchants(context.Now.AddHours(-2))));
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
                new("Sample supply merchant", "Sample Reach", at, [new(DemoObservations.HealingTonic, DemoObservations.HealingTonicName, 230, null, false) { BundleQuantity = 1 }])
            ]
        };
}
