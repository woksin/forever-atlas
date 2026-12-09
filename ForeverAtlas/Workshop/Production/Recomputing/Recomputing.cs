using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workshop.Production.Previewing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workshop.Production.Recomputing;

[Command]
public record RecomputeProductionPlan(PlanId PlanId, WorkspaceId WorkspaceId, Guid Revision, string Fingerprint) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => PlanId is null ? EventSourceId.Unspecified : PlanId;

    [Unprotected("The multi-key evidence and prices are inputs to a point-in-time preview; the injected plan and workspace guard the saved revision and active status.")]
    public async Task<Result<PlanPreview, ValidationResult>> Provide(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, SavedPlan? current,
        IReadModels rm, TimeProvider clock, IEnumerable<IItemPriceLookup> prices)
    {
        if (workspace is not { IsDeleted: false } || current is not { IsArchived: false } || current.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("No active plan with this ID in the workspace.", [nameof(PlanId)]);
        }

        if (current.Revision != Revision)
        {
            return ValidationResult.Error("Preview the latest saved revision before replacing it.", [nameof(Revision)]);
        }

        var preview = await PlanPreview.Create(WorkspaceId, current.Snapshot.Inputs, rm, clock, prices);
        return preview.Fingerprint == Fingerprint
            ? preview
            : ValidationResult.Error("The computed plan changed. Preview it again before replacing the saved steps.", [nameof(Fingerprint)]);
    }

    public IEnumerable<object> Handle(PlanPreview preview, SavedPlan current)
    {
        // A restored snapshot (ADR 0200) was never checked against this workspace. Recording the recompute is what
        // says it now has been, also when the fresh plan is the same.
        if (current.StepInputs is not null && preview.Fingerprint == current.Fingerprint && !current.IsRestored)
        {
            return [];
        }

        var revision = Guid.NewGuid();
        return [new PlanRecomputed(preview.Snapshot, revision, preview.Fingerprint), new ProductionPlanStepInputsRecorded(revision, preview.StepInputs)];
    }
}

public class RecomputeProductionPlanValidator : CommandValidator<RecomputeProductionPlan>
{
    public RecomputeProductionPlanValidator()
    {
        RuleFor(command => command.Revision).Must((command, _) => command.Fingerprint is { Length: 64 })
            .WithMessage("Preview the latest saved revision before replacing it.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("production-plan-recomputed")]
public record PlanRecomputed(PlanSnapshot Snapshot, Guid Revision, string Fingerprint);
