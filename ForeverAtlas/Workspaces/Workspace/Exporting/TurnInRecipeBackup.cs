using ForeverAtlas.Progression.Reputation.TurnIns;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

internal static class TurnInRecipeBackup
{
    internal static TurnInRecipe[]? From(TurnInRecipeBook? book) => book?.Recipes is { Length: > 0 } recipes
        ? [.. recipes.OrderBy(recipe => recipe.FactionId)] : null;

    internal static bool Valid(TurnInRecipe[] recipes)
    {
        var seen = new HashSet<int>();
        return recipes.Length <= TurnInRecipeBook.MaximumEntries && recipes.All(recipe => recipe is not null &&
            recipe.IsValid() && seen.Add(recipe.FactionId));
    }
}
