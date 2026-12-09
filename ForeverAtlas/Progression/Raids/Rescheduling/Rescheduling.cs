using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Raids.Rescheduling;

/// <summary>
/// Moves a raid plan to a new instant. The earlier instants stay in the plan's history.
/// </summary>
[Command]
public record RescheduleRaidPlan(RaidPlanId RaidPlanId, DateTimeOffset PlannedAt, RaidTimeZoneId? TimeZoneId)
{
    public Result<RaidPlanRescheduled, ValidationResult> Handle(RaidPlan? plan)
    {
        if (plan is null)
        {
            return ValidationResult.Error("The raid plan does not exist.", [nameof(RaidPlanId)]);
        }

        if (plan.Cancelled)
        {
            return ValidationResult.Error("A cancelled raid plan cannot be rescheduled.", [nameof(RaidPlanId)]);
        }

        return new RaidPlanRescheduled(PlannedAt.ToUniversalTime(), string.IsNullOrWhiteSpace(TimeZoneId?.Value) ? plan.TimeZoneId : TimeZoneId?.Value);
    }
}

public class RescheduleRaidPlanValidator : CommandValidator<RescheduleRaidPlan>
{
    public RescheduleRaidPlanValidator()
    {
        RuleFor(command => command.RaidPlanId).NotNull().NotEqual(RaidPlanId.NotSet);
        RuleFor(command => command.PlannedAt).NotEqual(default(DateTimeOffset));
        RuleFor<RaidTimeZoneId?>(command => command.TimeZoneId).Must(zone => Planning.RaidTimeZones.IsKnown(zone?.Value))
            .WithMessage("The time zone is not a known time zone id.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("raid-plan-rescheduled")]
public record RaidPlanRescheduled(DateTimeOffset PlannedAt, string? TimeZoneId);
