using ForeverAtlas.Content;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Forecasting.Baselines;
using ForeverAtlas.Forecasting.Fixture;

namespace ForeverAtlas.Forecasting;

/// <summary>
/// Bridges the content timeline to forecasting: the verified facts that touch an item, with the instant each became known.
/// </summary>
public static class ForecastMarkers
{
    internal static async Task<IEnumerable<ContentTimelineEntry>> GetTimeline(ForecastSeriesKey market, IReadModels readModels) =>
        market == FixturePriceHistorySource.Market ? await readModels.GetInstances<ContentTimelineEntry>() : [];

    internal static async Task<IEnumerable<ContentTimelineEntry>> GetForecastTimeline(ForecastSeriesKey market, IReadModels readModels)
    {
        if (market == FixturePriceHistorySource.Market)
            return (await readModels.GetInstances<ContentTimelineEntry>()).Where(fact => fact.IsFixture);
        if (ObservedScope(market) is not { } scope) return [];

        var announcements = (await readModels.GetInstances<ContentAnnouncement>())
            .Where(row => !row.IsFixture && Matches(row.Region.Value, scope.Region) && Matches(row.Ruleset.Value, scope.Ruleset))
            .ToDictionary(row => row.Id);
        if (announcements.Count == 0) return [];
        return (await readModels.GetInstances<ContentTimelineEntry>())
            .Where(fact => !fact.IsFixture && announcements.ContainsKey(fact.AnnouncementId));
    }

    internal static (string Region, string Ruleset)? ObservedScope(ForecastSeriesKey market)
    {
        var parts = market?.Value?.Split(':', 4);
        if (parts is not { Length: 4 } || parts[0] != "market" || parts[1] != "observed") return null;
        var scope = parts[3].Split('/');
        return scope is [var region, var ruleset, var house] && region is not ("" or "unknown") && ruleset is not ("" or "unknown") && house != ""
            ? (region, ruleset) : null;
    }

    static bool Matches(string declared, string canonical) =>
        string.Equals(declared.Trim().Replace(' ', '-'), canonical, StringComparison.OrdinalIgnoreCase);

    static DateTimeOffset KnownAt(ContentTimelineEntry fact) => fact.Audit
        .Where(entry => entry.Action is FactAuditAction.Verified or FactAuditAction.Rescheduled)
        .Select(entry => entry.At).Append(fact.VerifiedAt!.Value).Max();

    /// <summary>
    /// Selects verified facts with an effective instant whose impact graph reaches the item.
    /// Tentative, rejected and cancelled facts are left out.
    /// </summary>
    /// <param name="item">The item of the price series; matched against content subjects of kind item with the same key.</param>
    /// <param name="timeline">The content timeline.</param>
    /// <param name="catalog">The relation catalog the impact graph walks.</param>
    /// <param name="includeMarketReleases">Also includes release facts scoped to the market, without a narrower subject.</param>
    /// <returns>Markers ordered by effective instant.</returns>
    public static IReadOnlyList<ForecastMarker> For(PriceItemKey item, IEnumerable<ContentTimelineEntry> timeline, IContentImpactCatalog catalog, bool includeMarketReleases = false)
    {
        var subject = new ContentSubject(ContentSubjectKind.Item, item.Value);
        return
        [
            .. timeline
                .Where(fact => fact.Status.DrivesPlans() && fact.VerifiedAt is not null && fact.EffectiveAt is not null &&
                    (ContentImpactGraph.Touches(fact.Subjects, subject, catalog) ||
                        (includeMarketReleases && fact.Kind == ContentFactKind.Release && fact.Subjects.All(affected => affected.Kind == ContentSubjectKind.ContentKey))))
                .Select(fact => new ForecastMarker(KnownAt(fact), fact.EffectiveAt!.Value, fact.Id.Value.ToString())
                { Kind = fact.Kind.ToString(), Label = fact.Assertion })
                .OrderBy(marker => marker.EffectiveAt)
        ];
    }
}
