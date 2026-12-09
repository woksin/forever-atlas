using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Content.Timeline.Rescheduling;

[Command]
public record RescheduleRelease(FactId FactId, DateTimeOffset NewEffectiveAt, ContentReviewer? Reviewer, ReleaseChangeReason Reason)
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

        return new ContentReleaseRescheduled(fact.EffectiveAt, NewEffectiveAt.ToUniversalTime(), fact.RegionalRule, Reviewer!.Value.Trim(), Reason.Value.Trim());
    }
}

public class RescheduleReleaseValidator : CommandValidator<RescheduleRelease>
{
    public RescheduleReleaseValidator()
    {
        RuleFor(command => command.FactId).NotNull().NotEqual(FactId.NotSet);
        RuleFor(command => command.NewEffectiveAt).NotEqual(default(DateTimeOffset));
        RuleFor(command => command.Reviewer == null ? null : command.Reviewer.Value)
            .NotEmpty().MaximumLength(80)
            .OverridePropertyName(nameof(RescheduleRelease.Reviewer));
        RuleFor(command => command.Reason == null ? null : command.Reason.Value)
            .NotEmpty().MaximumLength(500)
            .OverridePropertyName(nameof(RescheduleRelease.Reason));
    }
}

[OwnedBy(EventOwnership.Global)]
[EventType("content-release-rescheduled")]
public record ContentReleaseRescheduled(
    DateTimeOffset? PreviousEffectiveAt,
    DateTimeOffset NewEffectiveAt,
    string? RegionalRule,
    string Reviewer,
    string? Reason = null);
