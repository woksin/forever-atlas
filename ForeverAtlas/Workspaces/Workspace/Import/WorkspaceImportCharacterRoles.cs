using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddCharacterRoles()
        {
            if (export.CharacterRoles is not { Length: > 0 } entries) return null;
            if (!AreValidRoleAssignments(entries)) return $"The character roles section {Invalid}";

            var restored = 0;
            foreach (var entry in entries)
            {
                if (Character(entry.CharacterId) is not { } character)
                {
                    Warn(WorkspaceImportWarnings.CharacterRolesCharacterNotFound);
                    continue;
                }

                // The live command refuses a character the workspace archived, so a merge leaves the entry out (ADR 0191).
                if (IsArchivedHere(character))
                {
                    Warn(WorkspaceImportWarnings.CharacterRolesCharacterRetired);
                    continue;
                }

                // The old character keeps its own roles, even if it will be archived or linked away by this import.
                Events.Add(new(character, new CharacterRolesSet([.. entry.Roles.Order()])));
                restored++;
            }
            Sections.Add(new(WorkspaceImportSections.CharacterRoles, restored, entries.Length - restored));
            return null;
        }

        static bool AreValidRoleAssignments(CharacterRolesExport[] entries) =>
            entries.Length <= WorkspaceImportLimits.MaxCharacters && entries.All(IsRoleAssignment) &&
            entries.Select(entry => entry.CharacterId).Distinct().Count() == entries.Length;

        static bool IsRoleAssignment(CharacterRolesExport? entry) =>
            entry is { Roles.Length: > 0 } && entry.CharacterId != Guid.Empty && CharacterRolesSet.IsValid(entry.Roles);
    }
}
