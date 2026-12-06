using ForeverAtlas.Progression.Reputation.TurnIns.Saving;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddReputationTurnIns()
        {
            if (export.ReputationTurnIns is not { Length: > 0 } recipes) return null;
            if (!TurnInRecipeBackup.Valid(recipes)) return $"The reputation turn-ins section {Invalid}";

            foreach (var recipe in recipes)
                Events.Add(new(workspace, new ReputationTurnInSaved(workspace, recipe.Trimmed())));

            Sections.Add(new(WorkspaceImportSections.ReputationTurnIns, recipes.Length, 0));
            return null;
        }
    }
}
