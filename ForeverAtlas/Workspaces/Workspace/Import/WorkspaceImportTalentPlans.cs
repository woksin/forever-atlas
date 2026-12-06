using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Characters.Talents.SettingTarget;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddTalentPlans()
        {
            if (export.TalentPlans is not { Length: > 0 } entries) return null;
            if (!TalentPlansExport.Valid(entries)) return $"The talent plans section {Invalid}";

            var owners = new HashSet<CharacterId>();
            var restored = 0;
            foreach (var entry in entries)
            {
                var character = Entered(entry.CharacterId);
                if (character is null || IsRetiredHere(character) || (seed is not null && IsLinkedAway(entry.CharacterId)))
                {
                    Warn(WorkspaceImportWarnings.TalentPlansCharacterUnavailable);
                    continue;
                }
                if (!owners.Add(character)) return $"The talent plans section {Invalid}";

                foreach (var build in entry.CanonicalBuilds()) Events.Add(new(character, new TalentBuildSaved(workspace, build)));
                if (entry.TargetBuildId is { } target) Events.Add(new(character, new TalentBuildTargetSet(workspace, target)));
                restored++;
            }
            Sections.Add(new(WorkspaceImportSections.TalentPlans, restored, entries.Length - restored));
            return null;
        }
    }
}
