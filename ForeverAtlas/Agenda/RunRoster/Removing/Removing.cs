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

namespace ForeverAtlas.Agenda.RunRoster.Removing;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record RemoveRun(WorkspaceId WorkspaceId, RunSheetId SheetId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RunRemoved, ValidationResult> Handle(WorkspaceContents? workspace, RunRosterBook? book, TimeProvider clock)
    {
        if (!RunRosterRules.Active(workspace, WorkspaceId)) return RunRosterRules.InactiveWorkspace();
        if (book.Find(WorkspaceId, SheetId, RunRosterRules.CalendarDay(clock.GetUtcNow())) is null) return RunRosterRules.MissingSheet();
        return new RunRemoved(WorkspaceId, SheetId);
    }
}

public class RemoveRunValidator : CommandValidator<RemoveRun>
{
    public RemoveRunValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.SheetId).NotEmpty();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("run-roster-run-removed")]
public record RunRemoved(WorkspaceId WorkspaceId, RunSheetId SheetId);
