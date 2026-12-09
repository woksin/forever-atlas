using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Timeline.Listing;

namespace ForeverAtlas.Content.Facts.Rejecting;

[Command]
public record RejectContentFact(FactId FactId, ContentReviewer? Reviewer, FactRejectionReason Reason)
{
    public Result<ContentFactRejected, ValidationResult> Handle(ContentTimelineEntry? fact)
    {
        if (fact is null)
        {
            return ValidationResult.Error("The fact does not exist.", [nameof(FactId)], state: "unknown-fact");
        }

        if (fact.Status != ContentFactStatus.Tentative)
        {
            return ValidationResult.Error($"Only a tentative fact can be rejected; this one is {fact.Status}.", [nameof(FactId)], state: "not-tentative");
        }

        return new ContentFactRejected(Reviewer!.Value.Trim(), Reason);
    }
}

public class RejectContentFactValidator : CommandValidator<RejectContentFact>
{
    public RejectContentFactValidator()
    {
        RuleFor(command => command.FactId).NotNull().NotEqual(FactId.NotSet);
        RuleFor(command => command.Reviewer == null ? null : command.Reviewer.Value)
            .NotEmpty().MaximumLength(80)
            .OverridePropertyName(nameof(RejectContentFact.Reviewer));
        RuleFor(command => command.Reason).IsInEnum();
    }
}
