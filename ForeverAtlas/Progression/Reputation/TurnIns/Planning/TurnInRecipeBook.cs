using ForeverAtlas.Progression.Reputation.TurnIns.Removing;
using ForeverAtlas.Progression.Reputation.TurnIns.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Reputation.TurnIns.Planning;

[ReadModel]
public record TurnInRecipeBook(WorkspaceId Id, TurnInRecipe[] Recipes)
{
    public const int MaximumEntries = 100;

    internal TurnInRecipe? Find(int factionId) => Recipes.FirstOrDefault(recipe => recipe.FactionId == factionId);

    public static TurnInRecipeBook Reduce(ReputationTurnInSaved saved, TurnInRecipeBook? current) =>
        new(saved.WorkspaceId, [.. (current?.Recipes ?? []).Where(recipe => recipe.FactionId != saved.Recipe.FactionId).Append(saved.Recipe)]);

    public static TurnInRecipeBook? Reduce(ReputationTurnInRemoved removed, TurnInRecipeBook? current) => current is null
        ? null : current with { Recipes = [.. current.Recipes.Where(recipe => recipe.FactionId != removed.FactionId)] };

    public static TurnInRecipeBook? Reduce(WorkspaceDeleted deleted, TurnInRecipeBook? current) => null;
}
