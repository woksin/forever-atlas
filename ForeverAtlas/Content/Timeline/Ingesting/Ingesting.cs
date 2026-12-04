using Cratis.Arc.Chronicle.Commands;
using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Content.Timeline.Ingesting;

/// <summary>
/// Manual link entry. Nothing is fetched: the reviewer supplies the link, a short headline key and the scope.
/// </summary>
[Command]
public record IngestContentAnnouncement(
    string SourceUrl,
    string HeadlineKey,
    DateTimeOffset? PublishedAt,
    GameRegion Region,
    GameRuleset Ruleset)
{
    public (AnnouncementId, ContentAnnouncementObserved) Handle([GeneratedValue] AnnouncementId id, TimeProvider clock) =>
        (id, new(SourceUrl.Trim(), HeadlineKey.Trim(), PublishedAt, clock.GetUtcNow(), Region ?? GameRegion.Unknown, Ruleset ?? GameRuleset.Unknown, null, false));
}

public class IngestContentAnnouncementValidator : CommandValidator<IngestContentAnnouncement>
{
    /// <summary>Headline keys are short labels, never article text.</summary>
    public const int MaxHeadlineKeyLength = 120;

    public IngestContentAnnouncementValidator()
    {
        RuleFor(command => command.SourceUrl).NotEmpty().MaximumLength(2000)
            .Must(url => Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
            .WithMessage("The source must be an absolute http or https link.");
        RuleFor(command => command.HeadlineKey).NotEmpty().MaximumLength(MaxHeadlineKeyLength);
    }
}
