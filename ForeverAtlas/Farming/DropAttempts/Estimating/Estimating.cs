using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Farming.DropAttempts.Tracking;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.DropAttempts.Estimating;

[Command]
public record SetDropChanceEstimate(DropTargetId TargetId, DropChanceEstimate? Chance)
{
    public Result<DropChanceEstimateSet, ValidationResult> Handle(DropTarget? target) =>
        target is null
            ? ValidationResult.Error("The drop target does not exist.", [nameof(TargetId)])
            : new DropChanceEstimateSet(Chance?.Value);
}

public class SetDropChanceEstimateValidator : CommandValidator<SetDropChanceEstimate>
{
    public SetDropChanceEstimateValidator() =>
        RuleFor<DropChanceEstimate?>(command => command.Chance).Must(chance => DropChance.IsValid(chance?.Value))
            .WithMessage("Your estimate must be above 0% and at most 100%.");
}

/// <summary>
/// The player set or cleared their own per-attempt estimate. Null means unknown.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("drop-chance-estimate-set")]
public record DropChanceEstimateSet(double? Chance);
