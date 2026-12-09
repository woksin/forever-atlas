using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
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

        var name = Name?.Value;
        return string.IsNullOrWhiteSpace(name) || name.Trim().Length > 120
            ? ValidationResult.Error("Give the plan a name of 1 to 120 characters.", [nameof(Name)])
            : new PlanRenamed(name.Trim());
    }

    public IEnumerable<PlanRenamed> Handle(PlanRenamed renamed, SavedPlan current) => current.Name?.Value == renamed.Name ? [] : [renamed];
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("production-plan-renamed")]
public record PlanRenamed(string Name);
