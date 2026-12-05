using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Progression.Raids.Plans;

namespace ForeverAtlas.Progression.Raids.Cancellation;

/// <summary>
/// Cancels a raid plan. The plan and its history stay readable. Cancelling again is accepted and changes nothing.
/// </summary>
[Command]
public record CancelRaidPlan(RaidPlanId RaidPlanId, RaidPlanCancelReason Reason)
{
    public Result<RaidPlanCancelled, ValidationResult> Handle(RaidPlan? plan) =>
        plan is null
            ? ValidationResult.Error("The raid plan does not exist.", [nameof(RaidPlanId)])
            : new RaidPlanCancelled(Reason);
}

public class CancelRaidPlanValidator : CommandValidator<CancelRaidPlan>
{
    public CancelRaidPlanValidator()
    {
        RuleFor(command => command.RaidPlanId).NotNull().NotEqual(RaidPlanId.NotSet);
        RuleFor(command => command.Reason).IsInEnum();
    }
}

[EventType("raid-plan-cancelled")]
public record RaidPlanCancelled(RaidPlanCancelReason Reason);
