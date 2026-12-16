using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Agenda.RunRoster.Listing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Agenda.RunRoster.AddingSlot;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record AddRunSlot(WorkspaceId WorkspaceId, RunSheetId SheetId, [property: NotAudited] SlotDetails Details) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RunSlotAdded, ValidationResult> Handle(WorkspaceContents? workspace, RunRosterBook? book, TimeProvider clock)
    {
        if (!RunRosterRules.Active(workspace, WorkspaceId)) return RunRosterRules.InactiveWorkspace();
        if (book.Find(WorkspaceId, SheetId, RunRosterRules.CalendarDay(clock.GetUtcNow())) is not { } sheet) return RunRosterRules.MissingSheet();
        if (sheet.Slots.Length >= RunRosterRules.MaximumSlots)
            return ValidationResult.Error("This run sheet has reached its slot limit.", [nameof(SheetId)]);
        return new RunSlotAdded(WorkspaceId, SheetId, new(Guid.NewGuid()), Details.Normalized());
    }
}

public class AddRunSlotValidator : CommandValidator<AddRunSlot>
{
    public AddRunSlotValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.SheetId).NotEmpty();
        RuleFor(command => command.Details).RequireSlotDetails();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("run-roster-slot-added")]
public record RunSlotAdded(WorkspaceId WorkspaceId, RunSheetId SheetId, RunSlotId SlotId, SlotDetails Details);
