using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Agenda.Reminders.Reassigning;

/// <summary>Reassigns a reminder (or makes it workspace-wide) without changing its occurrence or snooze.</summary>
[EventType("reminder-character-changed")]
public record ReminderCharacterChanged(CharacterId? CharacterId);
