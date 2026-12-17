using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market;
using ForeverAtlas.Workshop.Production.Previewing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workshop.Production.Saving;

[Command]
public record SaveProductionPlan(
    WorkspaceId WorkspaceId, ProductionPlanName? Name, RecipeId? RecipeId, ProductionQuantity Quantity, MarketKey? MarketKey,
    CharacterId? CrafterId, string Fingerprint)
{
    [Unprotected("The multi-key evidence and prices are inputs to a point-in-time preview; the injected workspace guards active status and crafter ownership.")]
    public async Task<Result<PlanPreview, ValidationResult>> Provide(
        WorkspaceContents? workspace,
        IReadModels rm, TimeProvider clock, IEnumerable<IItemPriceLookup> prices)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }

        if (CrafterId is not null && !WorkspaceContents.OwnsCharacter(workspace, CrafterId))
        {
            return ValidationResult.Error("Crafter not found in this workspace.", [nameof(CrafterId)]);
        }

        var inputs = new PlanInputs(RecipeId?.Value ?? 0, Quantity?.Value ?? 0, MarketKey?.Value ?? string.Empty, CrafterId);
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
                new(id, new PlanSaved(WorkspaceId, Name!.Value.Trim(), preview.Snapshot, revision, preview.Fingerprint)),
                new(id, new ProductionPlanStepInputsRecorded(revision, preview.StepInputs)),
                new(WorkspaceId, new WorkspaceProductionPlanIndexed(id.Value))
            ]);
    }
}

public class SaveProductionPlanValidator : CommandValidator<SaveProductionPlan>
{
    public SaveProductionPlanValidator()
    {
        RuleFor(command => command.Name == null ? null : command.Name.Value).Must(name => !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 120)
            .OverridePropertyName(nameof(SaveProductionPlan.Name))
            .WithMessage("Give the plan a name of 1 to 120 characters.");
    }
}

/// <param name="RestoredSnapshotAt">
/// Set only when the plan was restored from a workspace export (ADR 0200): when its snapshot was computed in the
/// workspace it came from. The plan keeps that date and is marked as restored; its prices are as old as that.
/// </param>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("production-plan-saved")]
public record PlanSaved(WorkspaceId WorkspaceId, string Name, PlanSnapshot Snapshot, Guid Revision, string Fingerprint,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTimeOffset? RestoredSnapshotAt = null);
