using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddConsumableGroups()
        {
            if (export.ConsumableGroups is not { Length: > 0 } entries) return null;
            if (!ConsumableGroupExport.Valid(entries)) return $"The consumable substitution groups section {Invalid}";

            foreach (var entry in entries)
                Events.Add(new(workspace, new ConsumableGroupSaved(workspace, entry.ToGroup())));
            Sections.Add(new(WorkspaceImportSections.ConsumableGroups, entries.Length, 0));
            return null;
        }
    }
}
