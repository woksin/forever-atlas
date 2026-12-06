using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddRosterPlans()
        {
            if (export.RosterPlans is not { Length: > 0 } entries) return null;
            if (!RosterPlanExport.Valid(entries)) return $"The roster plans section {Invalid}";

            var owners = new HashSet<CharacterId>();
            var restored = 0;
            foreach (var entry in entries)
            {
                var owner = Entered(entry.CharacterId);
                if (owner is null || IsRetiredHere(owner) || (seed is not null && IsLinkedAway(entry.CharacterId)))
                {
                    Warn(WorkspaceImportWarnings.RosterPlanCharacterUnavailable);
                    continue;
                }
                if (!owners.Add(owner)) return $"The roster plans section {Invalid}";
                Events.Add(new(owner, new RosterPlanSet(workspace, entry.Plan.Canonical())));
                restored++;
            }
            Sections.Add(new(WorkspaceImportSections.RosterPlans, restored, entries.Length - restored));
            return null;
        }
    }
}
