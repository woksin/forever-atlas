using ForeverAtlas.Goals.Gold.Reserving;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddCharacterGoldReserves()
        {
            if (export.CharacterGoldReserves is not { Length: > 0 } entries) return null;
            if (!ValidReserves(entries)) return $"The character gold reserves section {Invalid}";

            var restored = 0;
            foreach (var entry in entries)
            {
                if (Character(entry.CharacterId) is not { } character)
                {
                    Warn(WorkspaceImportWarnings.CharacterGoldReserveCharacterNotFound);
                    continue;
                }

                // The live command refuses a character the workspace archived, so a merge leaves the entry out (ADR 0191).
                if (IsArchivedHere(character))
                {
                    Warn(WorkspaceImportWarnings.CharacterGoldReserveCharacterRetired);
                    continue;
                }

                Events.Add(new(character, new CharacterGoldReserveSet(entry.ReserveCopper)));
                restored++;
            }
            Sections.Add(new(WorkspaceImportSections.CharacterGoldReserves, restored, entries.Length - restored));
            return null;
        }

        static bool ValidReserves(CharacterGoldReserveExport[] entries)
        {
            if (entries.Length > WorkspaceImportLimits.MaxCharacters) return false;
            var seen = new HashSet<Guid>();
            return entries.All(entry => entry is { ReserveCopper: { } copper, CharacterId: var id } &&
                id != Guid.Empty && seen.Add(id) && CharacterGoldReserveSet.IsValid(copper));
        }
    }
}
