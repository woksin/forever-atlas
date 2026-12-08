using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workshop.Production.Archiving;

[Command]
public record ArchiveProductionPlan(PlanId PlanId, WorkspaceId WorkspaceId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => PlanId is null ? EventSourceId.Unspecified : PlanId;

    public Result<ArchiveDecision, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, SavedPlan? current) =>
        workspace is { IsDeleted: false } && current is not null && current.WorkspaceId == WorkspaceId
            ? new ArchiveDecision(!current.IsArchived)
            : ValidationResult.Error("No plan with this ID in the workspace.", [nameof(PlanId)]);

    public IEnumerable<PlanArchived> Handle(ArchiveDecision decision) => decision.ShouldAppend ? [new()] : [];

    public sealed record ArchiveDecision(bool ShouldAppend);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("production-plan-archived")]
public record PlanArchived;
