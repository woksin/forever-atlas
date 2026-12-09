using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Content;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Content.Timeline.Listing;

namespace ForeverAtlas.Market.Opportunities.Demand;

internal sealed class ReleaseDemand(IContentImpactCatalog catalog)
{
    static readonly TimeSpan _lead = TimeSpan.FromDays(7);

    internal IEnumerable<ItemDemand> For(ContentTimelineEntry fact, ContentAnnouncement announcement, MarketKey market, DateTimeOffset asOf)
    {
        if (!MatchesMarket(market, announcement.Region, announcement.Ruleset) ||
            UpcomingWindow(fact, announcement, asOf) is not { } window) yield break;

        var named = ItemIds(fact.Subjects).ToHashSet();
        foreach (var item in named) yield return new(item, window);

        // The installed catalog is currently synthetic. Do not use it to infer links in real markets.
        if (!catalog.IsFixture)
        {
            var (subjects, _) = ContentImpactGraph.Walk(fact.Subjects, catalog);
            var indirect = window with
            {
                Basis = nameof(DemandBasis.Catalog), Confidence = nameof(ConfidenceClass.Low), CatalogSource = catalog.SourceLabel
            };
            foreach (var item in ItemIds(subjects.Select(subject => subject.Subject)).Distinct().Where(item => !named.Contains(item)))
                yield return new(item, indirect);
        }
    }

    static DemandWindow? UpcomingWindow(ContentTimelineEntry fact, ContentAnnouncement announcement, DateTimeOffset asOf)
    {
        if (!IsVerifiedRelease(fact, announcement) || fact is not { EffectiveAt: { } effective, VerifiedAt: { } verified } ||
            !DemandFeatures.IsUpcoming(effective, asOf)) return null;

        // The current view cannot reconstruct older revisions. Do not use a corrected date before it was recorded.
        var known = fact.Audit.Select(step => step.At).Append(verified).Append(announcement.ObservedAt)
            .Append(announcement.PublishedAt ?? announcement.ObservedAt).Max();
        if (known > asOf) return null;

        var start = effective - _lead;
        var confidence = fact.Confidence == ConfidenceClass.Low ? nameof(ConfidenceClass.Low) : nameof(ConfidenceClass.Medium);
        return new(fact.Id.Value.ToString("D"), nameof(DemandEventKind.ContentRelease), announcement.HeadlineKey?.Value ?? string.Empty,
            nameof(DemandBasis.NamedInRelease), confidence, effective.ToUniversalTime(), (known > start ? known : start).ToUniversalTime(),
            effective.ToUniversalTime(), known.ToUniversalTime(), announcement.PublishedAt?.ToUniversalTime());
    }

    static bool IsVerifiedRelease(ContentTimelineEntry fact, ContentAnnouncement announcement) =>
        fact is { IsFixture: false, Kind: ContentFactKind.Release } && !announcement.IsFixture &&
        fact.AnnouncementId == announcement.Id && fact.Status.DrivesPlans();

    static bool MatchesMarket(MarketKey market, GameRegion region, GameRuleset ruleset) =>
        market.Value.Split('/') is [_, _, var house] && region != GameRegion.Unknown && ruleset != GameRuleset.Unknown &&
        MarketKey.For(region.Value, ruleset.Value, house) == market;

    static IEnumerable<int> ItemIds(IEnumerable<ContentSubject> subjects)
    {
        foreach (var subject in subjects.Where(subject => subject.Kind == ContentSubjectKind.Item))
        {
            var key = subject.Key.Value;
            if (int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var id) &&
                id > 0 && id.ToString(CultureInfo.InvariantCulture) == key)
                yield return id;
        }
    }
}
