using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Timeline.Listing;

namespace ForeverAtlas.Content.Timeline.Cancellation;

[Command]
public record CancelRelease(FactId FactId, string Reviewer, string Reason)
{
    public Result<ContentReleaseCancelled, ValidationResult> Handle(ContentTimelineEntry? fact) =>
        fact is { Kind: ContentFactKind.Release } && fact.Status.DrivesPlans()
            ? new ContentReleaseCancelled(Reviewer.Trim(), Reason.Trim())
            : ValidationResult.Error("Only a confirmed release can be cancelled.", [nameof(FactId)]);
}

public class CancelReleaseValidator : CommandValidator<CancelRelease>
{
    public CancelReleaseValidator()
    {
        RuleFor(command => command.FactId).NotNull().NotEqual(FactId.NotSet);
        RuleFor(command => command.Reviewer).NotEmpty().MaximumLength(80);
        RuleFor(command => command.Reason).NotEmpty().MaximumLength(500);
    }
}

[EventType("content-release-cancelled")]
public record ContentReleaseCancelled(string Reviewer, string? Reason = null);
