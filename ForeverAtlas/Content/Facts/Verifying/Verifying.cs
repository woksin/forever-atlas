using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Timeline.Listing;

namespace ForeverAtlas.Content.Facts.Verifying;

/// <summary>
/// Human verification. Only a tentative fact can be verified; nothing is verified automatically.
/// </summary>
[Command]
public record VerifyContentFact(FactId FactId, string Verifier, DateTimeOffset? EffectiveAt)
{
    public Result<ContentFactVerified, ValidationResult> Handle(ContentTimelineEntry? fact, TimeProvider clock)
    {
        if (fact is null)
        {
            return ValidationResult.Error("The fact does not exist.", [nameof(FactId)], state: "unknown-fact");
        }

        if (fact.Status != ContentFactStatus.Tentative)
        {
            return ValidationResult.Error($"Only a tentative fact can be verified; this one is {fact.Status}.", [nameof(FactId)], state: "not-tentative");
        }

        return new ContentFactVerified(Verifier.Trim(), clock.GetUtcNow(), EffectiveAt ?? fact.ProposedEffectiveAt);
    }
}

public class VerifyContentFactValidator : CommandValidator<VerifyContentFact>
{
    public VerifyContentFactValidator()
    {
        RuleFor(command => command.FactId).NotNull().NotEqual(FactId.NotSet);
        RuleFor(command => command.Verifier).NotEmpty().MaximumLength(80);
    }
}
