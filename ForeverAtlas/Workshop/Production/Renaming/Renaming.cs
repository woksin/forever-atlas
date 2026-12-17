using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workshop.Production.Renaming;

[Command]
public record RenameProductionPlan(PlanId PlanId, WorkspaceId WorkspaceId, ProductionPlanName? Name) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => PlanId is null ? EventSourceId.Unspecified : PlanId;

    public Result<PlanRenamed, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, SavedPlan? current)
    {
        if (workspace is not { IsDeleted: false } || current is not { IsArchived: false } || current.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("No active plan with this ID in the workspace.", [nameof(PlanId)]);
        }

        return new PlanRenamed(Name!.Value.Trim());
    }

    public IEnumerable<PlanRenamed> Handle(PlanRenamed renamed, SavedPlan current) => current.Name?.Value == renamed.Name ? [] : [renamed];
}

public class RenameProductionPlanValidator : CommandValidator<RenameProductionPlan>
{
    public RenameProductionPlanValidator()
    {
        RuleFor(command => command.Name == null ? null : command.Name.Value).Must(name => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 120)
            .OverridePropertyName(nameof(RenameProductionPlan.Name))
            .WithMessage("Give the plan a name of 1 to 120 characters.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("production-plan-renamed")]
public record PlanRenamed(string Name);
