using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Content.Timeline.Cancellation;

[Command]
public record CancelRelease(FactId FactId, ContentReviewer? Reviewer, ReleaseChangeReason Reason)
{
    public Result<ContentReleaseCancelled, ValidationResult> Handle(ContentTimelineEntry? fact) =>
        fact is { Kind: ContentFactKind.Release } && fact.Status.DrivesPlans()
            ? new ContentReleaseCancelled(Reviewer!.Value.Trim(), Reason.Value.Trim())
            : ValidationResult.Error("Only a confirmed release can be cancelled.", [nameof(FactId)]);
}

public class CancelReleaseValidator : CommandValidator<CancelRelease>
{
    public CancelReleaseValidator()
    {
        RuleFor(command => command.FactId).NotNull().NotEqual(FactId.NotSet);
        RuleFor(command => command.Reviewer == null ? null : command.Reviewer.Value)
            .NotEmpty().MaximumLength(80)
            .OverridePropertyName(nameof(CancelRelease.Reviewer));
        RuleFor(command => command.Reason == null ? null : command.Reason.Value)
            .NotEmpty().MaximumLength(500)
            .OverridePropertyName(nameof(CancelRelease.Reason));
    }
}

[OwnedBy(EventOwnership.Global)]
[EventType("content-release-cancelled")]
public record ContentReleaseCancelled(string Reviewer, string? Reason = null);
