using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Professions.Recipes.Bands;

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("recipe-difficulty-bands-observed")]
public record RecipeDifficultyBandsObserved(
    WorkspaceId WorkspaceId, CharacterId CharacterId, ImportBatchId ImportBatchId, ExportedRecipeBands Section);

/// <summary>
/// Latest nonempty partial scan for each of a character's most recently observed professions.
/// </summary>
[ReadModel]
public record RecipeDifficultyBands(Guid Id, WorkspaceId WorkspaceId, CharacterId CharacterId, RecipeBandScan[] Scans)
{
    public static ISubject<IEnumerable<RecipeDifficultyBands>> RecipeBandsForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels readModels) =>
        readModels.Observe<RecipeDifficultyBands>(row => row.WorkspaceId == workspaceId && row.CharacterId == characterId);

    public static RecipeDifficultyBands? Reduce(WorkspaceItemRemoved removed, RecipeDifficultyBands? current) => null;
    public static RecipeDifficultyBands? Reduce(RecipeBandsRemovedWithWorkspace removed, RecipeDifficultyBands? current) => null;

    public static RecipeDifficultyBands Reduce(RecipeDifficultyBandsObserved observed, RecipeDifficultyBands? current, EventContext context)
    {
        var scans = (current?.Scans ?? []).Concat(observed.Section.Scans)
            .OrderByDescending(scan => scan.ObservedAt)
            .DistinctBy(scan => ProfessionKeys.ForRecipeCatalog(scan.ProfessionKey))
            .Take(ExportedRecipes.MaximumBooks);
        return new(Guid.Parse(context.EventSourceId.Value), observed.WorkspaceId, observed.CharacterId, [.. scans]);
    }

    internal static EventSourceId Stream(WorkspaceId workspaceId, CharacterId characterId) =>
        new(ObservationIdentifier.For("recipe-difficulty-bands", workspaceId, characterId.Value.ToString("N")).ToString());
}
