using ForeverAtlas.Characters.WeaponSkills.Tracking;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddTrackedWeaponTypes()
        {
            if (export.TrackedWeaponTypes is not { Length: > 0 } entries) return null;
            if (!TrackedWeaponTypesExport.Valid(entries)) return $"The tracked weapon types section {Invalid}";

            var restored = 0;
            foreach (var entry in entries)
            {
                if (Entered(entry.CharacterId) is not { } character || IsRetiredHere(character))
                {
                    Warn(WorkspaceImportWarnings.TrackedWeaponTypeCharacterUnavailable);
                    continue;
                }
                Events.Add(new(character, new TrackedWeaponTypeSet(entry.WeaponType.Trim())));
                restored++;
            }
            Sections.Add(new(WorkspaceImportSections.TrackedWeaponTypes, restored, entries.Length - restored));
            return null;
        }
    }
}
