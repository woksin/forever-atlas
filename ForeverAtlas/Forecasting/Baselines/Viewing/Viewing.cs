using ForeverAtlas.Content.Impact;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Forecasting.Backtests;

namespace ForeverAtlas.Forecasting.Baselines.Viewing;

/// <summary>
/// A series that can be forecast.
/// </summary>
[ReadModel]
public record ForecastSeries(ForecastSeriesKey Market, string MarketName, PriceItemKey Item, string ItemName, bool IsFixture)
{
    public static async Task<IEnumerable<ForecastSeries>> AvailableSeries(IPriceHistorySource prices) =>
        (await prices.ListSeries(CancellationToken.None))
            .Select(series => new ForecastSeries(series.Market, series.MarketName, series.Item, series.ItemName, series.IsFixture));
}

/// <summary>A fixed-size page of matching series for the Forecasting pickers.</summary>
[ReadModel]
public record ForecastSeriesPage(ForecastSeries[] Series, string Term, int Page, bool HasNext)
{
    const int PageSize = 25;
    const int MaxPage = 999;
    const int MaxTermLength = 80;

    public static async Task<ForecastSeriesPage> SearchSeries(string? term, int pageIndex, IPriceHistorySource prices)
    {
        var search = term?.Trim() ?? string.Empty;
        search = search[..Math.Min(search.Length, MaxTermLength)];
        var page = Math.Clamp(pageIndex, 0, MaxPage);
        var skip = page * PageSize;
        var found = new List<ForecastSeries>(PageSize);
        await foreach (var series in prices.BrowseSeries(CancellationToken.None))
        {
            if (!Matches(series, search)) continue;
            if (skip > 0)
            {
                skip--;
                continue;
            }

            if (found.Count == PageSize) return new([.. found], search, page, page < MaxPage);
            found.Add(new(series.Market, series.MarketName, series.Item, series.ItemName, series.IsFixture));
        }

        return new([.. found], search, page, false);
    }

    static bool Matches(PriceSeriesDescriptor series, string term) =>
        series.ItemName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
        series.MarketName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
        series.Item.Value.Contains(term, StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// One model's forecast next to its record against naive on this series and horizon.
/// </summary>
/// <param name="ModelId">Model identifier.</param>
/// <param name="ModelVersion">Model version.</param>
/// <param name="Name">Display name.</param>
/// <param name="Explanation">How the estimate is made.</param>
/// <param name="IsBaseline">True for the naive baseline.</param>
/// <param name="Quantiles">The range, or null when no forecast is given.</param>
/// <param name="EventAdjusted">True when a content change altered the estimate or range.</param>
/// <param name="Verdict">Comparison with naive over the walk-forward cutoffs in the data window.</param>
/// <param name="EvaluatedCutoffs">Cutoffs the verdict rests on.</param>
/// <param name="MeanRelativeError">The model's mean relative error on those cutoffs.</param>
/// <param name="NaiveMeanRelativeError">The naive baseline's mean relative error on the same cutoffs.</param>
/// <param name="IntervalCoverage">Share of realized prices inside the range; about 0.8 when calibrated.</param>
public record ModelForecast(
    string ModelId,
    string ModelVersion,
    string Name,
    string Explanation,
    bool IsBaseline,
    ForecastQuantiles? Quantiles,
    bool EventAdjusted,
    NaiveVerdict Verdict,
    int EvaluatedCutoffs,
    double? MeanRelativeError,
    double? NaiveMeanRelativeError,
    double? IntervalCoverage);

public record ForecastContentMarker(string FactId, DateTimeOffset KnownAt, DateTimeOffset EffectiveAt)
{
    public string? Label { get; init; }
}

public record ForecastEventAdjustment(
    bool Applied, ForecastQuantiles Range, ForecastContentMarker[] Events, int Evaluated, int HistoricalEvents,
    double? AdjustedRelativeError, double? ControlRelativeError, double? AdjustedCoverage, double? ControlCoverage);

/// <summary>
/// The forecast for one series and horizon at the moment of asking, with everything needed to judge it:
/// cutoff, data window, missing data, confidence with reasons, the naive baseline and each model's record against it.
/// Computed on read; nothing is stored.
/// </summary>
[ReadModel]
public record ForecastView(
    ForecastSeriesKey Market,
    PriceItemKey Item,
    string ItemName,
    ForecastHorizon Horizon,
    bool IsFixture,
    string SourceLabel,
    DateTimeOffset Cutoff,
    DateTimeOffset? WindowStart,
    DateTimeOffset? WindowEnd,
    int Observations,
    int MissingPrices,
    long? LastPriceCopper,
    DateTimeOffset? LastPricedAt,
    ForecastUnavailableReason Unavailable,
    ForecastConfidence? Confidence,
    IEnumerable<ConfidenceReason> ConfidenceReasons,
    IEnumerable<ModelForecast> Models,
    IEnumerable<ForecastContentMarker> ContentMarkers,
    IEnumerable<PriceObservation> Series)
{
    public PriceHistoryDepth? HistoryDepth { get; init; }

    public ForecastEventAdjustment? EventAdjustment { get; init; }

    const int MaxSeriesPoints = 240;
    const int ShortHistoryReturns = 100;
    const double MissingShareLimit = 0.2;
    static readonly TimeSpan _agingAfter = TimeSpan.FromHours(2);
    static readonly TimeSpan _contentLookback = TimeSpan.FromDays(7);

    public static async Task<ForecastView?> ForecastForItem(
        ForecastSeriesKey market,
        PriceItemKey item,
        ForecastHorizon horizon,
        IPriceHistorySource prices,
        IContentImpactCatalog catalog,
        IReadModels readModels,
        TimeProvider clock)
    {
        if (!Enum.IsDefined(horizon)) return null;

        var cutoff = clock.GetUtcNow();
        var history = await prices.GetHistory(new(market, item), cutoff - ForecastEngine.DataWindow, cutoff, CancellationToken.None);
        if (history is null)
        {
            return null;
        }

        var observations = history.Observations;
        var points = ForecastEngine.Points(observations);
        var depth = PriceHistoryDepth.From(observations.Where(point => point.PriceCopper is > 0)
            .Select(point => new PriceScanDay(point.ObservedAt, point.Aggregate?.Samples ?? 1)));
        var markers = ForecastMarkers.For(item, await ForecastMarkers.GetForecastTimeline(market, readModels), catalog, includeMarketReleases: ForecastMarkers.ObservedScope(market) is not null);
        var unavailable = ForecastEngine.Open(points, markers, cutoff, horizon, out var window);

        // The record against naive comes from walking forward over the same data window the forecast uses.
        IReadOnlyList<ModelScore> scores = points.Length == 0
            ? []
            : WalkForward.Run(points, markers, horizon, points[0].At, cutoff, ForecastModels.All).Scores;
        var eventModel = ForecastModels.All.OfType<EventAwareMedian>().Single();
        var adjustment = window is null ? null : CalendarAdjustment(points, markers, window, eventModel);
        var models = ForecastModels.All.Where(model => model != eventModel || adjustment is { Applied: true }).Select(model =>
        {
            var score = scores.FirstOrDefault(candidate => candidate.ModelId == model.Id);
            var estimate = window is null ? (ModelEstimate?)null : model.Estimate(window);
            return new ModelForecast(
                model.Id,
                model.Version,
                model.Name,
                model.Explanation,
                model.IsBaseline,
                estimate is null ? null : ForecastEngine.Range(window!, estimate.Value),
                estimate?.EventAdjusted ?? false,
                score?.Verdict ?? (model.IsBaseline ? NaiveVerdict.Baseline : NaiveVerdict.NotEvaluated),
                score?.Evaluated ?? 0,
                score?.MeanRelativeError,
                score?.NaiveMeanRelativeError,
                score?.IntervalCoverage);
        }).ToArray();

        ConfidenceReason[] reasons = window is null ? [] : ReasonsFor(window, observations.Count, points.Length, observations.Any(observation => observation.Aggregate is not null));
        ForecastConfidence? confidence = window is null ? null : reasons.Length switch
        {
            0 => ForecastConfidence.High,
            1 => ForecastConfidence.Medium,
            _ => ForecastConfidence.Low
        };

        return new(
            market,
            item,
            history.ItemName,
            horizon,
            history.IsFixture,
            history.SourceLabel,
            cutoff,
            observations.Count > 0 ? observations[0].ObservedAt : (DateTimeOffset?)null,
            observations.Count > 0 ? observations[^1].ObservedAt : (DateTimeOffset?)null,
            observations.Count,
            observations.Count - points.Length,
            points.Length > 0 ? (long)points[^1].Price : (long?)null,
            points.Length > 0 ? points[^1].At : (DateTimeOffset?)null,
            unavailable,
            confidence,
            reasons,
            models,
            markers.Where(marker => marker.KnownAt <= cutoff).Select(marker => new ForecastContentMarker(marker.Reference, marker.KnownAt, marker.EffectiveAt) { Label = marker.Label }).ToArray(),
            SeriesFor(observations, cutoff, horizon)) { HistoryDepth = depth, EventAdjustment = adjustment };
    }

    static ForecastEventAdjustment? CalendarAdjustment(
        PricePoint[] points, IReadOnlyList<ForecastMarker> markers, ForecastWindow window, EventAwareMedian model)
    {
        var estimate = model.Estimate(window);
        if (!estimate.EventAdjusted) return null;

        var (candidate, control, events, enabled) = EventAdjustments.Compare(points, markers, window, model);
        return new(enabled, ForecastEngine.Range(window, estimate),
            [.. EventAdjustments.ActiveMarkers(window).Select(marker => new ForecastContentMarker(marker.Reference, marker.KnownAt, marker.EffectiveAt) { Label = marker.Label })],
            candidate.Evaluated, events, candidate.MeanRelativeError, control.MeanRelativeError,
            candidate.IntervalCoverage, control.IntervalCoverage);
    }

    static ConfidenceReason[] ReasonsFor(ForecastWindow window, int observations, int priced, bool aggregated)
    {
        var reasons = new List<ConfidenceReason>();
        if (window.Cutoff - window.Last.At > _agingAfter)
        {
            reasons.Add(ConfidenceReason.AgingObservation);
        }

        if (observations > 0 && (observations - priced) / (double)observations > MissingShareLimit)
        {
            reasons.Add(ConfidenceReason.MissingObservations);
        }

        if (window.HorizonLogReturns.Length < ShortHistoryReturns)
        {
            reasons.Add(ConfidenceReason.ShortHistory);
        }

        if (window.Markers.Any(marker => marker.EffectiveAt >= window.Cutoff - _contentLookback && marker.EffectiveAt <= window.Cutoff + window.Horizon.Duration()))
        {
            reasons.Add(ConfidenceReason.ContentChangeNearby);
        }

        if (aggregated)
        {
            reasons.Add(ConfidenceReason.AggregatedHistory);
        }

        return [.. reasons];
    }

    /// <summary>Recent observations for the chart, thinned to a bounded number of points. Missing prices stay missing.</summary>
    static PriceObservation[] SeriesFor(IReadOnlyList<PriceObservation> observations, DateTimeOffset cutoff, ForecastHorizon horizon)
    {
        var span = horizon.Duration() * 4;
        var from = cutoff - (span < TimeSpan.FromDays(7) ? TimeSpan.FromDays(7) : span);
        var recent = observations.Where(observation => observation.ObservedAt >= from).ToArray();
        var stride = (int)Math.Ceiling(recent.Length / (double)MaxSeriesPoints);
        return stride <= 1 ? recent : [.. recent.Where((_, index) => index % stride == 0 || index == recent.Length - 1)];
    }
}
