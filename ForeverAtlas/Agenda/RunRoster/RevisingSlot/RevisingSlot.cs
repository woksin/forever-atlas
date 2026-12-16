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

namespace ForeverAtlas.Agenda.RunRoster.RevisingSlot;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record ReviseRunSlot(WorkspaceId WorkspaceId, RunSheetId SheetId, RunSlotId SlotId, [property: NotAudited] SlotDetails Details) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RunSlotRevised, ValidationResult> Handle(WorkspaceContents? workspace, RunRosterBook? book, TimeProvider clock)
    {
        if (!RunRosterRules.Active(workspace, WorkspaceId)) return RunRosterRules.InactiveWorkspace();
        if (book.Find(WorkspaceId, SheetId, RunRosterRules.CalendarDay(clock.GetUtcNow())) is not { } sheet) return RunRosterRules.MissingSheet();
        if (!sheet.Slots.Any(slot => slot.Id == SlotId)) return RunRosterRules.MissingSlot();
        return new RunSlotRevised(WorkspaceId, SheetId, SlotId, Details.Normalized());
    }
}

public class ReviseRunSlotValidator : CommandValidator<ReviseRunSlot>
{
    public ReviseRunSlotValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.SheetId).NotEmpty();
        RuleFor(command => command.SlotId).NotEmpty();
        RuleFor(command => command.Details).RequireSlotDetails();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("run-roster-slot-revised")]
public record RunSlotRevised(WorkspaceId WorkspaceId, RunSheetId SheetId, RunSlotId SlotId, SlotDetails Details);
