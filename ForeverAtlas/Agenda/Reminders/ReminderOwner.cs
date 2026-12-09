using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Agenda.Reminders;

internal static class ReminderOwner
{
    internal static bool CanAct(Reminder reminder, WorkspaceContents? workspace, CharacterDirectoryEntry? character) =>
        workspace is { IsDeleted: false } && IsActive(reminder.WorkspaceId, reminder.CharacterId, character);

    internal static bool IsActive(WorkspaceId workspaceId, CharacterId? owner, CharacterDirectoryEntry? character) =>
        owner is null || (character is { RetiredAt: null } && character.Id == owner && character.WorkspaceId == workspaceId);
}
