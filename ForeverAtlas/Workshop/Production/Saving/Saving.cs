using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Workshop.Production.Previewing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workshop.Production.Saving;

[Command]
public record SaveProductionPlan(
    WorkspaceId WorkspaceId, string Name, int RecipeId, int Quantity, string MarketKey,
    CharacterId? CrafterId, string Fingerprint)
{
    [Unprotected("Holdings, professions and prices are advisory snapshot inputs checked against the preview; the injected workspace read guards the append.")]
    public async Task<Result<PlanPreview, ValidationResult>> Provide(
        WorkspaceContents? workspace,
        IReadModels rm, TimeProvider clock, IEnumerable<IItemPriceLookup> prices)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }

        if (string.IsNullOrWhiteSpace(Name) || Name.Trim().Length > 120)
        {
            return ValidationResult.Error("Give the plan a name of 1 to 120 characters.", [nameof(Name)]);
        }

        if (CrafterId is not null && !WorkspaceContents.OwnsCharacter(workspace, CrafterId))
        {
            return ValidationResult.Error("Crafter not found in this workspace.", [nameof(CrafterId)]);
        }

        var inputs = new PlanInputs(RecipeId, Quantity, MarketKey, CrafterId);
        if (!inputs.IsValid || Fingerprint is not { Length: 64 })
        {
            return ValidationResult.Error("Preview a production plan before saving.", [nameof(Fingerprint)]);
        }

        var preview = await PlanPreview.Create(WorkspaceId, inputs, rm, clock, prices);
        if (preview.Fingerprint != Fingerprint || preview.Snapshot.Plan.ProducerId is null)
        {
            return ValidationResult.Error("No matching plan with an eligible crafter. Preview it again before saving.", [nameof(Fingerprint)]);
        }

        return preview;
    }

    public (PlanId, IEnumerable<EventForEventSourceId>) Handle(PlanPreview preview, [GeneratedValue] PlanId id)
    {
        var revision = Guid.NewGuid();
        return (id,
            [
                new(id, new PlanSaved(WorkspaceId, Name.Trim(), preview.Snapshot, revision, preview.Fingerprint)),
                new(id, new ProductionPlanStepInputsRecorded(revision, preview.StepInputs)),
                new(WorkspaceId, new WorkspaceProductionPlanIndexed(id.Value))
            ]);
    }
}

/// <param name="RestoredSnapshotAt">
/// Set only when the plan was restored from a workspace export (ADR 0200): when its snapshot was computed in the
/// workspace it came from. The plan keeps that date and is marked as restored; its prices are as old as that.
/// </param>
[EventType("production-plan-saved")]
public record PlanSaved(WorkspaceId WorkspaceId, string Name, PlanSnapshot Snapshot, Guid Revision, string Fingerprint,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTimeOffset? RestoredSnapshotAt = null);
