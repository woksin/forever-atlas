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

namespace ForeverAtlas.Agenda.RunRoster.Planning;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record PlanRun(WorkspaceId WorkspaceId, [property: NotAudited] RunDetails Details) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RunPlanned, ValidationResult> Handle(WorkspaceContents? workspace, RunRosterBook? book, TimeProvider clock)
    {
        if (!RunRosterRules.Active(workspace, WorkspaceId)) return RunRosterRules.InactiveWorkspace();
        var today = RunRosterRules.CalendarDay(clock.GetUtcNow());
        if (!Details.Retained(today)) return RunRosterRules.ExpiredDate();
        if (book is not null && book.Id == WorkspaceId && book.RetainedAt(today).Count() >= RunRosterRules.MaximumSheets)
            return ValidationResult.Error("This workspace has reached its run sheet limit.", [nameof(WorkspaceId)]);
        return new RunPlanned(WorkspaceId, new(Guid.NewGuid()), Details.Normalized());
    }
}

public class PlanRunValidator : CommandValidator<PlanRun>
{
    public PlanRunValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Details).RequireRunDetails();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("run-roster-run-planned")]
public record RunPlanned(WorkspaceId WorkspaceId, RunSheetId SheetId, RunDetails Details);
