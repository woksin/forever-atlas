using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Content.Timeline.Ingesting;

public record AnnouncementSourceUrl(string Value) : ConceptAs<string>(Value);

/// <summary>
/// Manual link entry. Nothing is fetched: the reviewer supplies the link, a short headline key and the scope.
/// </summary>
[Command]
public record IngestContentAnnouncement(
    AnnouncementSourceUrl SourceUrl,
    HeadlineKey? HeadlineKey,
    DateTimeOffset? PublishedAt,
    GameRegion Region,
    GameRuleset Ruleset)
{
    public (AnnouncementId, ContentAnnouncementObserved) Handle([GeneratedValue] AnnouncementId id, TimeProvider clock) =>
        (id, new(SourceUrl.Value.Trim(), HeadlineKey!.Value.Trim(), PublishedAt, clock.GetUtcNow(), Region ?? GameRegion.Unknown, Ruleset ?? GameRuleset.Unknown, null, false));
}

public class IngestContentAnnouncementValidator : CommandValidator<IngestContentAnnouncement>
{
    /// <summary>Headline keys are short labels, never article text.</summary>
    public const int MaxHeadlineKeyLength = 120;

    public IngestContentAnnouncementValidator()
    {
        RuleFor(command => command.SourceUrl == null ? null : command.SourceUrl.Value)
            .NotEmpty().MaximumLength(2000)
            .Must(url => Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
            .WithMessage("The source must be an absolute http or https link.")
            .OverridePropertyName(nameof(IngestContentAnnouncement.SourceUrl));
        RuleFor(command => command.HeadlineKey == null ? null : command.HeadlineKey.Value)
            .NotEmpty().MaximumLength(MaxHeadlineKeyLength)
            .OverridePropertyName(nameof(IngestContentAnnouncement.HeadlineKey));
    }
}
