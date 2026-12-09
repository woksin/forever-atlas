using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.Reminders.Recurring;

[Command]
public record CreateRecurringReminder(WorkspaceId WorkspaceId, CharacterId? CharacterId, ReminderText Text, ReminderRecurrence Recurrence)
{
    public Result<FirstOccurrence, ValidationResult> Provide(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(CharacterId))] CharacterDirectoryEntry? character,
        TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (!ReminderOwner.IsActive(WorkspaceId, CharacterId, character))
            return ValidationResult.Error("Choose an active character in this workspace.", [nameof(CharacterId)]);
        if (ReminderSchedule.Parse(Recurrence)?.FirstAfter(clock.GetUtcNow()) is not { } dueAt)
            return ValidationResult.Error("Choose a valid start date, local time, IANA time zone and repeat interval.", [nameof(Recurrence)]);

        return new FirstOccurrence(dueAt);
    }

    public (ReminderId, IEnumerable<EventForEventSourceId>) Handle(FirstOccurrence first, [GeneratedValue] ReminderId id) =>
        (id, Events(id, first.DueAt));

    internal IEnumerable<EventForEventSourceId> Events(ReminderId id, DateTimeOffset dueAt) =>
    [
        new(id, new RecurringReminderCreated(WorkspaceId, CharacterId, Text.Value.Trim(), Recurrence, dueAt.ToUniversalTime())),
        new(WorkspaceId, new WorkspaceRecurringReminderIndexed(id.Value))
    ];

    public sealed record FirstOccurrence(DateTimeOffset DueAt);
}

public class CreateRecurringReminderValidator : CommandValidator<CreateRecurringReminder>
{
    public CreateRecurringReminderValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Text == null ? null : command.Text.Value)
            .NotEmpty().MaximumLength(300)
            .OverridePropertyName(nameof(CreateRecurringReminder.Text));
        RuleFor(command => command.Recurrence).Must(rule => ReminderSchedule.Parse(rule) is not null)
            .WithMessage("Enter a start date and local time, an IANA time zone, and a repeat interval of 1 to 365 days.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("recurring-reminder-created")]
public record RecurringReminderCreated(WorkspaceId WorkspaceId, CharacterId? CharacterId, string Text, ReminderRecurrence Recurrence, DateTimeOffset DueAt);
