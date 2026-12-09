using Cratis.Arc.Commands;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Timeline.Listing;

namespace ForeverAtlas.Content.Facts.Proposing;

public record ContentAssertion(string Value) : ConceptAs<string>(Value);

/// <summary>
/// Proposes a structured assertion extracted from an announcement. A proposed fact stays tentative until verified.
/// </summary>
[Command]
public record ProposeContentFact(
    AnnouncementId AnnouncementId,
    ContentFactKind Kind,
    ContentAssertion Assertion,
    IEnumerable<ContentSubject> Subjects,
    DateTimeOffset? ProposedEffectiveAt,
    ConfidenceClass Confidence)
{
    public Result<ContentAnnouncement, ValidationResult> Provide([LookUpBy(nameof(AnnouncementId))] ContentAnnouncement? announcement)
    {
        if (announcement is null || announcement.Id == AnnouncementId.NotSet)
        {
            return ValidationResult.Error("The announcement this fact cites does not exist.", [nameof(AnnouncementId)], state: "unknown-announcement");
        }

        return announcement;
    }

    public (FactId, ContentFactProposed) Handle(ContentAnnouncement announcement, [GeneratedValue] FactId id) =>
        (id, new(announcement.Id, Kind, Assertion.Value.Trim(), Subjects.Distinct().ToArray(), ProposedEffectiveAt, FactProposer.Human, Confidence, false));
}

public class ProposeContentFactValidator : CommandValidator<ProposeContentFact>
{
    /// <summary>Assertions are short structured statements, never copied article text.</summary>
    public const int MaxAssertionLength = 200;

    public const int MaxSubjects = 50;

    public ProposeContentFactValidator()
    {
        RuleFor(command => command.AnnouncementId).NotNull().NotEqual(AnnouncementId.NotSet);
        RuleFor(command => command.Kind).IsInEnum();
        RuleFor(command => command.Confidence).IsInEnum();
        RuleFor(command => command.Assertion == null ? null : command.Assertion.Value)
            .NotEmpty().MaximumLength(MaxAssertionLength)
            .OverridePropertyName(nameof(ProposeContentFact.Assertion));
        RuleFor(command => command.Subjects)
            .Must(subjects => subjects is not null && subjects.Take(MaxSubjects + 1).Count() is >= 1 and <= MaxSubjects)
            .WithMessage($"A fact names 1 to {MaxSubjects} affected subjects.")
            .DependentRules(() => RuleForEach(command => command.Subjects).NotNull().ChildRules(subject =>
            {
                subject.RuleFor(value => value.Kind).IsInEnum();
                subject.RuleFor(value => value.Key).NotNull().Must(key => !string.IsNullOrWhiteSpace(key?.Value));
            }));
    }
}
