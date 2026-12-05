using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workshop.Production.Renaming;

[Command]
public record RenameProductionPlan(PlanId PlanId, WorkspaceId WorkspaceId, string Name) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => PlanId is null ? EventSourceId.Unspecified : PlanId;

    public Result<PlanRenamed, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, SavedPlan? current)
    {
        if (workspace is not { IsDeleted: false } || current is not { IsArchived: false } || current.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("No active plan with this ID in the workspace.", [nameof(PlanId)]);
        }

        return string.IsNullOrWhiteSpace(Name) || Name.Trim().Length > 120
            ? ValidationResult.Error("Give the plan a name of 1 to 120 characters.", [nameof(Name)])
            : new PlanRenamed(Name.Trim());
    }

    public IEnumerable<PlanRenamed> Handle(PlanRenamed renamed, SavedPlan current) => current.Name == renamed.Name ? [] : [renamed];
}

[EventType("production-plan-renamed")]
public record PlanRenamed(string Name);
