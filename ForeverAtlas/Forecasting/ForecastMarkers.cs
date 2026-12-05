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
    // Content facts do not yet have a scoped join to Market series. Keep the existing timeline join in the standalone demo only.
    internal static async Task<IEnumerable<ContentTimelineEntry>> GetTimeline(MarketKey market, IReadModels readModels) =>
        market == FixturePriceHistorySource.Market ? await readModels.GetInstances<ContentTimelineEntry>() : [];

    /// <summary>
    /// Selects verified facts with an effective instant whose impact graph reaches the item.
    /// Tentative, rejected and cancelled facts are left out.
    /// </summary>
    /// <param name="item">The item of the price series; matched against content subjects of kind item with the same key.</param>
    /// <param name="timeline">The content timeline.</param>
    /// <param name="catalog">The relation catalog the impact graph walks.</param>
    /// <returns>Markers ordered by effective instant.</returns>
    public static IReadOnlyList<ForecastMarker> For(PriceItemKey item, IEnumerable<ContentTimelineEntry> timeline, IContentImpactCatalog catalog)
    {
        var subject = new ContentSubject(ContentSubjectKind.Item, item.Value);
        return
        [
            .. timeline
                .Where(fact => fact.Status.DrivesPlans() && fact.VerifiedAt is not null && fact.EffectiveAt is not null &&
                    ContentImpactGraph.Touches(fact.Subjects, subject, catalog))
                .Select(fact => new ForecastMarker(fact.VerifiedAt!.Value, fact.EffectiveAt!.Value, fact.Id.Value.ToString()))
                .OrderBy(marker => marker.EffectiveAt)
        ];
    }
}
