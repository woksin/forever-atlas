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

namespace ForeverAtlas.Agenda.RunRoster.Revising;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record ReviseRun(WorkspaceId WorkspaceId, RunSheetId SheetId, [property: NotAudited] RunDetails Details) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RunRevised, ValidationResult> Handle(WorkspaceContents? workspace, RunRosterBook? book, TimeProvider clock)
    {
        if (!RunRosterRules.Active(workspace, WorkspaceId)) return RunRosterRules.InactiveWorkspace();
        var today = RunRosterRules.CalendarDay(clock.GetUtcNow());
        if (book.Find(WorkspaceId, SheetId, today) is null) return RunRosterRules.MissingSheet();
        if (!Details.Retained(today)) return RunRosterRules.ExpiredDate();
        return new RunRevised(WorkspaceId, SheetId, Details.Normalized());
    }
}

public class ReviseRunValidator : CommandValidator<ReviseRun>
{
    public ReviseRunValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.SheetId).NotEmpty();
        RuleFor(command => command.Details).RequireRunDetails();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("run-roster-run-revised")]
public record RunRevised(WorkspaceId WorkspaceId, RunSheetId SheetId, RunDetails Details);
