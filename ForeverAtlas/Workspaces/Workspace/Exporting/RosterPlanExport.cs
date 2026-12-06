using ForeverAtlas.Characters.RosterPlan;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>An authored plan keyed by its owner in the backup's character identity map.</summary>
public record RosterPlanExport(Guid CharacterId, RosterPlan Plan)
{
    internal static bool Valid(RosterPlanExport[] entries) => entries.Length <= Import.WorkspaceImportLimits.MaxCharacters &&
        entries.All(row => row is not null && row.CharacterId != Guid.Empty && RosterPlan.IsValid(row.Plan) && !row.Plan.IsEmpty) &&
        entries.DistinctBy(row => row.CharacterId).Count() == entries.Length;
}
