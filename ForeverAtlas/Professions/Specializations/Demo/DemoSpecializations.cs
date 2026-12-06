using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Recipes.Bands;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Professions.Specializations.Demo;

internal static class DemoSpecializations
{
    const int RecipeId = 9952101;
    const string RecipeName = "Sample reinforced stitch";

    internal static TrainerService TrainerListing => new(RecipeName, null, "available", 20, 500);

    internal static TrainerService SpecializationListing => new("Sample stitch specialization", null, "known", null, null);

    internal static RecipeVendorSnapshot MerchantListing(DateTimeOffset at) =>
        new("Sample pattern merchant", "Sample Reach", at,
            [new(9952102, $"Pattern: {RecipeName}", 1_200, 1, false) { BundleQuantity = 1 }]);

    // These are fictional observations on the existing streams, not Forever recipe or specialization facts.
    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace, CharacterId tailor, ImportBatchId batch, DateTimeOffset at)
    {
        var recipe = new ObservedRecipe(RecipeId, RecipeName, null, null, null, "green", null, null);
        yield return new(ObservedRecipeIdentity.Stream(workspace, tailor, Tailoring, recipe.Key),
            new KnownRecipeObserved(workspace, tailor, batch, new("forever-atlas-demo"), Tailoring, "Tailoring", 225, 300, at, recipe));
        yield return new(RecipeDifficultyBands.Stream(workspace, tailor), new RecipeDifficultyBandsObserved(workspace, tailor, batch,
            new(ExportedRecipeBands.CurrentVersion, SectionCompleteness.Partial, [new(Tailoring, 225, at, null, [new(RecipeId, RecipeName, "green")])])));
    }
}
