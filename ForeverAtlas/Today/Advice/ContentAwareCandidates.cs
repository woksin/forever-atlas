using System.Globalization;
using ForeverAtlas.Content;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Market;
using ForeverAtlas.Today.Planning;

namespace ForeverAtlas.Today.Advice;

/// <summary>
/// Flags candidates that a verified content fact touches, through the content impact graph. Pure. It adds a flag and an
/// evidence entry only: no score, eligibility or ranking input changes, and no forecast or scenario is read. Tentative,
/// rejected and cancelled facts are ignored; a rescheduled fact counts at its new effective instant. Whether the flag
/// also moves a candidate down within its tier is the player's opt-in, applied by the planning engine.
/// </summary>
public static class ContentAwareCandidates
{
    /// <summary>A fact that became effective this recently still counts.</summary>
    public static readonly TimeSpan RecentlyEffective = TimeSpan.FromDays(7);

    /// <summary>A fact that becomes effective within this horizon counts as upcoming.</summary>
    public static readonly TimeSpan Upcoming = TimeSpan.FromDays(14);

    /// <summary>
    /// Adds the content flag and evidence to the candidates an item subject of a qualifying fact reaches.
    /// The candidate's item is matched against content subjects of kind item whose key is the decimal item id.
    /// </summary>
    /// <param name="candidates">The candidates.</param>
    /// <param name="timeline">The content timeline.</param>
    /// <param name="announcements">The recorded announcements, for the source links.</param>
    /// <param name="catalog">The relation catalog the impact graph walks.</param>
    /// <param name="now">The planning instant.</param>
    /// <returns>The same candidates, in order, with flags where a fact applies.</returns>
    public static IReadOnlyList<ActivityCandidate> Annotate(
        IEnumerable<ActivityCandidate> candidates,
        IEnumerable<ContentTimelineEntry> timeline,
        IEnumerable<ContentAnnouncement> announcements,
        IContentImpactCatalog catalog,
        DateTimeOffset now)
    {
        var sources = announcements.GroupBy(announcement => announcement.Id).ToDictionary(group => group.Key, group => group.First().SourceUrl);
        var reach = timeline
            .Where(fact => fact.Status.DrivesPlans() && fact.EffectiveAt is { } at && at >= now - RecentlyEffective && at <= now + Upcoming)
            .OrderBy(fact => fact.EffectiveAt)
            .ThenBy(fact => fact.Id.Value)
            .Select(fact => (
                Affect: new ContentAffect(
                    fact.Id.Value, fact.Assertion, fact.Status, fact.EffectiveAt!.Value.ToUniversalTime(),
                    sources.GetValueOrDefault(fact.AnnouncementId), fact.IsFixture || catalog.IsFixture, catalog.SourceLabel),
                Previous: fact.PreviousEffectiveAt,
                Subjects: ContentImpactGraph.Walk(fact.Subjects, catalog).Subjects.Select(impacted => impacted.Subject).ToHashSet()))
            .ToArray();
        if (reach.Length == 0)
        {
            return [.. candidates];
        }

        return
        [
            .. candidates.Select(candidate =>
            {
                if (candidate.ItemId is not { } itemId)
                {
                    return candidate;
                }

                var subject = new ContentSubject(ContentSubjectKind.Item, itemId.ToString(CultureInfo.InvariantCulture));
                var hits = reach.Where(entry => entry.Subjects.Contains(subject)).ToArray();
                return hits.Length == 0
                    ? candidate
                    : candidate with
                    {
                        ContentAffects = [.. hits.Select(hit => hit.Affect)],
                        Evidence = [.. candidate.Evidence, .. hits.Select(hit => EvidenceOf(hit.Affect, hit.Previous, now))]
                    };
            })
        ];
    }

    static EvidenceRef EvidenceOf(ContentAffect affect, DateTimeOffset? previous, DateTimeOffset now)
    {
        var timing = affect.EffectiveAt > now ? "upcoming" : "recently effective";
        var moved = affect.Status == ContentFactStatus.Rescheduled && previous is { } before ? $", rescheduled from {before.ToUniversalTime():u}" : string.Empty;
        return new(
            "Content timeline",
            affect.IsFixture ? FactTypes.Fixture : FactTypes.Manual,
            $"Affected by \"{affect.Assertion}\", effective {affect.EffectiveAt:u} UTC ({timing}), status {affect.Status}{moved}. Relations: {affect.CatalogLabel}.",
            null,
            affect.IsFixture,
            false,
            affect.SourceUrl);
    }
}
