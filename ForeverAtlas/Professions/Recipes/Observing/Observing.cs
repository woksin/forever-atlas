using System.Buffers.Binary;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Professions.Recipes.Observing;

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("known-recipe-observed")]
public record KnownRecipeObserved(
    WorkspaceId WorkspaceId, CharacterId CharacterId, ImportBatchId ImportBatchId, SourceName Source,
    string ProfessionKey, string? ProfessionName, int? Rank, int? MaxRank, DateTimeOffset ObservedAt, ObservedRecipe Recipe);

/// <summary>
/// Latest positive observation for one character, profession and recipe. Partial scans and older imports cannot unlearn a recipe.
/// </summary>
[ReadModel]
public record KnownRecipeObservation(
    Guid Id, WorkspaceId WorkspaceId, CharacterId CharacterId, SourceName Source,
    string ProfessionKey, string? ProfessionName, int? Rank, int? MaxRank, DateTimeOffset ObservedAt, ObservedRecipe Recipe)
{
    public static ISubject<IEnumerable<KnownRecipeObservation>> KnownRecipesInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<KnownRecipeObservation>(recipe => recipe.WorkspaceId == workspaceId);

    public static KnownRecipeObservation? Reduce(WorkspaceItemRemoved removed, KnownRecipeObservation? current) => null;
    public static KnownRecipeObservation? Reduce(KnownRecipeRemovedWithWorkspace removed, KnownRecipeObservation? current) => null;

    public static KnownRecipeObservation Reduce(KnownRecipeObserved observed, KnownRecipeObservation? current, EventContext context) =>
        current is not null && current.ObservedAt >= observed.ObservedAt ? current : new(
            Guid.Parse(context.EventSourceId.Value), observed.WorkspaceId, observed.CharacterId, observed.Source,
            observed.ProfessionKey, observed.ProfessionName, observed.Rank, observed.MaxRank, observed.ObservedAt, observed.Recipe);
}

/// <summary>
/// The workspace's observed-only catalog. The newest observation supplies facts and every owner supplies provenance.
/// </summary>
[ReadModel]
public record ObservedRecipeCatalog(KnownRecipeObservation Latest, KnownRecipeObservation[] Observations)
{
    public static async Task<IEnumerable<ObservedRecipeCatalog>> ObservedCatalogForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Union(await rm.Current<KnownRecipeObservation>(row => row.WorkspaceId == workspaceId));

    internal static IEnumerable<ObservedRecipeCatalog> Union(IEnumerable<KnownRecipeObservation> rows) => rows
        .GroupBy(row => (row.ProfessionKey, row.Recipe.Key))
        .Select(group =>
        {
            var observations = group.OrderByDescending(row => row.ObservedAt).ThenBy(row => row.CharacterId.Value).ToArray();
            return new ObservedRecipeCatalog(observations[0], observations);
        });
}

internal static class ObservedRecipeIdentity
{
    internal static EventSourceId Stream(WorkspaceId workspaceId, CharacterId characterId, string professionKey, string recipeKey) =>
        new(ObservationIdentifier.For("known-recipe", workspaceId, characterId.Value.ToString("N"), professionKey, recipeKey).ToString());

    // The planner and saved plans already address recipes with positive Int32 ids. Keep the observed ids in a separate range.
    internal static int CatalogId(string professionKey, ObservedRecipe recipe)
    {
        var key = ObservationIdentifier.For("recipe-catalog", WorkspaceId.NotSet, professionKey, recipe.Key);
        return (BinaryPrimitives.ReadInt32BigEndian(key.ToByteArray(bigEndian: true)) & 0x3FFFFFFF) | 0x40000000;
    }

    internal static string CooldownGroup(int catalogId) => FormattableString.Invariant($"recipe:{catalogId}");
}
