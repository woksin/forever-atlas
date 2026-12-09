using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Reminders.Reassigning;

/// <summary>Reassigns a reminder (or makes it workspace-wide) without changing its occurrence or snooze.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("reminder-character-changed")]
public record ReminderCharacterChanged(CharacterId? CharacterId);
