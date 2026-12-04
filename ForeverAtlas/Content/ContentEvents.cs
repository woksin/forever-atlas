using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Content;

/// <summary>
/// A source link was recorded. Only the link, dates, scope and a short headline key are kept; never the article body.
/// </summary>
/// <param name="SourceUrl">Link to the source.</param>
/// <param name="HeadlineKey">Short reviewer-written key, not the article text.</param>
/// <param name="PublishedAt">When the source says it was published; null when unknown.</param>
/// <param name="ObservedAt">When this application first saw the link.</param>
/// <param name="Region">Region the announcement applies to.</param>
/// <param name="Ruleset">Ruleset the announcement applies to.</param>
/// <param name="ContentHash">Hash of the fetched source; null when the link was entered manually and never fetched.</param>
/// <param name="IsFixture">True for synthetic fixture data.</param>
[EventType("content-announcement-observed")]
public record ContentAnnouncementObserved(
    string SourceUrl,
    string HeadlineKey,
    DateTimeOffset? PublishedAt,
    DateTimeOffset ObservedAt,
    GameRegion Region,
    GameRuleset Ruleset,
    string? ContentHash,
    bool IsFixture);

[EventType("content-fact-proposed")]
public record ContentFactProposed(
    AnnouncementId AnnouncementId,
    ContentFactKind Kind,
    string Assertion,
    IEnumerable<ContentSubject> Subjects,
    DateTimeOffset? ProposedEffectiveAt,
    FactProposer Proposer,
    ConfidenceClass Confidence,
    bool IsFixture);

/// <summary>
/// A human verified the fact. <paramref name="VerifiedAt"/> is the instant from which the fact counts as known;
/// forecasts and backtests never use the fact for a cutoff before it.
/// </summary>
[EventType("content-fact-verified")]
public record ContentFactVerified(string Verifier, DateTimeOffset VerifiedAt, DateTimeOffset? EffectiveAt);

[EventType("content-fact-rejected")]
public record ContentFactRejected(string Reviewer, FactRejectionReason Reason);

[EventType("content-release-rescheduled")]
public record ContentReleaseRescheduled(DateTimeOffset? PreviousEffectiveAt, DateTimeOffset NewEffectiveAt, string? RegionalRule, string Reviewer);

[EventType("content-release-cancelled")]
public record ContentReleaseCancelled(string Reviewer);
