using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Reminders.Creating;

[Command]
public record CreateReminder(WorkspaceId WorkspaceId, CharacterId? CharacterId, ReminderText Text, DateTimeOffset DueAt)
{
    public Result<ActiveWorkspace, ValidationResult> Provide(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(CharacterId))] CharacterDirectoryEntry? character)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (!ReminderOwner.IsActive(WorkspaceId, CharacterId, character))
            return ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);

        return new ActiveWorkspace(workspace.Id);
    }

    // The event is addressed explicitly: the command also names a workspace and a character identity.
    public (ReminderId, IEnumerable<EventForEventSourceId>) Handle(ActiveWorkspace workspace, [GeneratedValue] ReminderId id) =>
        (id, [Event(id)]);

    internal EventForEventSourceId Event(ReminderId id) => new(id, new ReminderCreated(WorkspaceId, CharacterId, Text.Value.Trim(), DueAt));

    public sealed record ActiveWorkspace(WorkspaceId Id);
}

public class CreateReminderValidator : CommandValidator<CreateReminder>
{
    public CreateReminderValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Text == null ? null : command.Text.Value)
            .NotEmpty().MaximumLength(300)
            .OverridePropertyName(nameof(CreateReminder.Text));
        RuleFor(command => command.DueAt).NotEqual(default(DateTimeOffset));
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("reminder-created")]
public record ReminderCreated(WorkspaceId WorkspaceId, CharacterId? CharacterId, string Text, DateTimeOffset DueAt);
