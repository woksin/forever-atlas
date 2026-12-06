using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddProfessionSpecializations()
        {
            if (export.ProfessionSpecializations is not { Length: > 0 } entries) return null;
            if (!ProfessionSpecializationsExport.Valid(entries)) return $"The profession specializations section {Invalid}";

            var owners = new HashSet<CharacterId>();
            var restored = 0;
            foreach (var entry in entries)
            {
                var character = Entered(entry.CharacterId);
                if (character is null || IsRetiredHere(character) || (seed is not null && IsLinkedAway(entry.CharacterId)))
                {
                    Warn(WorkspaceImportWarnings.ProfessionSpecializationsCharacterUnavailable);
                    continue;
                }
                if (!owners.Add(character)) return $"The profession specializations section {Invalid}";

                foreach (var note in entry.CanonicalEntries()) Events.Add(new(character, new ProfessionSpecializationRecorded(workspace, note)));
                restored++;
            }
            Sections.Add(new(WorkspaceImportSections.ProfessionSpecializations, restored, entries.Length - restored));
            return null;
        }
    }
}
