using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Farming.DropAttempts.Tracking;

namespace ForeverAtlas.Farming.DropAttempts.Estimating;

[Command]
public record SetDropChanceEstimate(DropTargetId TargetId, double? Chance)
{
    public Result<DropChanceEstimateSet, ValidationResult> Handle(DropTarget? target) =>
        target is null
            ? ValidationResult.Error("The drop target does not exist.", [nameof(TargetId)])
            : new DropChanceEstimateSet(Chance);
}

public class SetDropChanceEstimateValidator : CommandValidator<SetDropChanceEstimate>
{
    public SetDropChanceEstimateValidator() =>
        RuleFor(command => command.Chance).Must(DropChance.IsValid)
            .WithMessage("Your estimate must be above 0% and at most 100%.");
}

/// <summary>
/// The player set or cleared their own per-attempt estimate. Null means unknown.
/// </summary>
[EventType("drop-chance-estimate-set")]
public record DropChanceEstimateSet(double? Chance);
