using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Reminders.Creating;

[Command]
public record CreateReminder(WorkspaceId WorkspaceId, CharacterId? CharacterId, string Text, DateTimeOffset DueAt)
{
    // The events are addressed explicitly: the command also names a workspace and a character identity.
    public (ReminderId, IEnumerable<EventForEventSourceId>) Handle([GeneratedValue] ReminderId id) =>
        (id, [new(id, new ReminderCreated(WorkspaceId, CharacterId, Text.Trim(), DueAt))]);
}

public class CreateReminderValidator : CommandValidator<CreateReminder>
{
    public CreateReminderValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Text).NotEmpty().MaximumLength(300);
        RuleFor(command => command.DueAt).NotEqual(default(DateTimeOffset));
    }
}

[EventType("reminder-created")]
public record ReminderCreated(WorkspaceId WorkspaceId, CharacterId? CharacterId, string Text, DateTimeOffset DueAt);
