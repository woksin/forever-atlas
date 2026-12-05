using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Timeline.Listing;

namespace ForeverAtlas.Content.Timeline.Rescheduling;

[Command]
public record RescheduleRelease(FactId FactId, DateTimeOffset NewEffectiveAt, string Reviewer, string Reason)
{
    public Result<ContentReleaseRescheduled, ValidationResult> Handle(ContentTimelineEntry? fact)
    {
        if (fact is not { Kind: ContentFactKind.Release } || !fact.Status.DrivesPlans())
        {
            return ValidationResult.Error("Only a confirmed release can be rescheduled.", [nameof(FactId)]);
        }

        if (fact.EffectiveAt == NewEffectiveAt)
        {
            return ValidationResult.Error("Choose a different effective date.", [nameof(NewEffectiveAt)]);
        }

        return new ContentReleaseRescheduled(fact.EffectiveAt, NewEffectiveAt.ToUniversalTime(), fact.RegionalRule, Reviewer.Trim(), Reason.Trim());
    }
}

public class RescheduleReleaseValidator : CommandValidator<RescheduleRelease>
{
    public RescheduleReleaseValidator()
    {
        RuleFor(command => command.FactId).NotNull().NotEqual(FactId.NotSet);
        RuleFor(command => command.NewEffectiveAt).NotEqual(default(DateTimeOffset));
        RuleFor(command => command.Reviewer).NotEmpty().MaximumLength(80);
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(500);
    }
}

[EventType("content-release-rescheduled")]
public record ContentReleaseRescheduled(
    DateTimeOffset? PreviousEffectiveAt,
    DateTimeOffset NewEffectiveAt,
    string? RegionalRule,
    string Reviewer,
    string? Reason = null);
