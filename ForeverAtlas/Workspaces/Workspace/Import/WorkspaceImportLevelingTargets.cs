using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddLevelingTargets()
        {
            if (export.LevelingTargets is not { Length: > 0 } entries) return null;
            if (!LevelingTargetExport.Valid(entries)) return $"The leveling targets section {Invalid}";

            var owners = new HashSet<CharacterId>();
            foreach (var entry in entries)
            {
                var owner = Entered(entry.CharacterId);
                if (owner is null || IsRetiredHere(owner) ||
                    (seed is not null && IsLinkedAway(entry.CharacterId)))
                {
                    Warn(WorkspaceImportWarnings.LevelingTargetCharacterUnavailable);
                    continue;
                }
                if (!owners.Add(owner)) return $"The leveling targets section {Invalid}";
                Events.Add(new(workspace, new LevelingTargetSet(workspace, entry.ToTarget(owner))));
            }
            Sections.Add(new(WorkspaceImportSections.LevelingTargets, owners.Count, entries.Length - owners.Count));
            return null;
        }
    }
}
