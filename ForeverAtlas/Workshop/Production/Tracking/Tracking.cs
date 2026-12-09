using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workshop.Production.Tracking;

[Command]
public record SetProductionPlanStep(PlanId PlanId, WorkspaceId WorkspaceId, Guid Revision, int StepIndex, bool IsCompleted) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => PlanId is null ? EventSourceId.Unspecified : PlanId;

    public Result<StepChange, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, SavedPlan? current)
    {
        if (workspace is not { IsDeleted: false } || current is not { IsArchived: false } || current.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("No active plan with this ID in the workspace.", [nameof(PlanId)]);
        }

        if (current.Revision != Revision || StepIndex >= current.Snapshot.StepCount)
        {
            return ValidationResult.Error("That step is not in the current saved revision.", [nameof(StepIndex)]);
        }

        return new StepChange(current.CompletedSteps.Contains(StepIndex) != IsCompleted);
    }

    public IEnumerable<EventForEventSourceId> Handle(StepChange change) => change.ShouldAppend
        ? [new(PlanId, IsCompleted ? new PlanStepCompleted(Revision, StepIndex) : new PlanStepUncompleted(Revision, StepIndex))]
        : [];

    public sealed record StepChange(bool ShouldAppend);
}

public class SetProductionPlanStepValidator : CommandValidator<SetProductionPlanStep>
{
    public SetProductionPlanStepValidator()
    {
        RuleFor(command => command.StepIndex).GreaterThanOrEqualTo(0)
            .WithMessage("That step is not in the current saved revision.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("production-plan-step-completed")]
public record PlanStepCompleted(Guid Revision, int StepIndex);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("production-plan-step-uncompleted")]
public record PlanStepUncompleted(Guid Revision, int StepIndex);
