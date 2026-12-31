using System.Reactive.Linq;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Localization;
using ForeverAtlas.Today.Advice;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Listing;

namespace ForeverAtlas.Farming.Routes.Ranking;

/// <summary>
/// One catalog route ranked for a workspace. The catalog benchmark is the prior; the player's measured
/// sessions pull the estimate towards their own median as samples accumulate. Every rate is copper per hour.
/// </summary>
[ReadModel]
public record FarmRouteRanking(
    int Rank,
    FarmRouteId RouteId,
    string Name,
    string Activity,
    string Area,
    int? RequiredLevel,
    int EstimatedMinutes,
    string Risks,
    long PriorCopperPerHour,
    string PriorSource,
    long EstimateCopperPerHour,
    FarmRankingConfidence Confidence,
    int MeasuredSessions,
    long? MeasuredMedianCopperPerHour,
    long? MeasuredLowCopperPerHour,
    long? MeasuredBestCopperPerHour,
    long? RealizedMedianCopperPerHour,
    int SessionsWithUnpricedLoot,
    DateTimeOffset? LastMeasuredAt,
    string CatalogVersion,
    bool IsSyntheticFixture,
    DateTimeOffset? RateWindowStart = null,
    DateTimeOffset? RateWindowEnd = null,
    IEnumerable<EvidenceNote>? StatedDefaults = null)
{
    /// <summary><see cref="Risks"/> with the key a page translates it by.</summary>
    public EvidenceNote? RiskNote { get; init; }

    /// <summary>The observed paces when enough sessions qualify for a range.</summary>
    public FarmRoutePaceRange? PaceRange { get; init; }

    public static ISubject<IEnumerable<FarmRouteRanking>> RankingForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<FarmSession>(session => session.WorkspaceId == workspaceId)
            .CombineLatest(
                rm.Observe<Workspace>(workspace => workspace.Id == workspaceId),
                (sessions, workspaces) => FarmRouteLearning.Rank(
                    sessions.Select(FarmSessionMath.ToView),
                    workspaces.Any(workspace => workspace.IsDemo)))
            .AsLiveQuery();
}

/// <summary>
/// The lower quartile, median and upper quartile of the route's measured copper per hour.
/// </summary>
public record FarmRoutePaceRange(long CalmCopperPerHour, long NormalCopperPerHour, long FastCopperPerHour);

/// <summary>
/// Ranks catalog routes from a prior and the measured sessions (spec 12.4).
/// </summary>
public static class FarmRouteLearning
{
    // The catalog benchmark counts as this many sessions, so one lucky run cannot outrank everything.
    const int PriorWeight = 2;

    // Sessions shorter than this do not count as a measurement.
    const long ShortestMeasuredSeconds = 600;

    const int MinimumPaceRangeSessions = 4;

    public static IEnumerable<FarmRouteRanking> Rank(IEnumerable<FarmSessionView> sessions, bool isDemoWorkspace = false)
    {
        var measured = sessions
            .Where(session => isDemoWorkspace || !session.IsSample)
            .Where(session => session is { State: FarmSessionState.Ended, RouteId: not null, ActiveSeconds: >= ShortestMeasuredSeconds })
            .ToLookup(session => session.RouteId!);

        return [.. FarmRouteCatalog.Routes
            .Select(route => Estimate(route, [.. measured[route.Id]]))
            .OrderByDescending(ranking => ranking.EstimateCopperPerHour)
            .Select((ranking, index) => ranking with { Rank = index + 1 })];
    }

    // One sentence for each default that replaced an empty input in this route's estimate.
    internal static IEnumerable<EvidenceNote> StatedDefaultsOf(int ratedSessions, bool anyRealizedFallback)
    {
        if (ratedSessions == 0)
        {
            yield return AdviceNotes.NoMeasuredSessionDefault();
        }

        if (anyRealizedFallback)
        {
            yield return AdviceNotes.RealizedRateDefault();
        }
    }

    static FarmRouteRanking Estimate(FarmRoute route, FarmSessionView[] sessions)
    {
        // Expected rate where the loot could be valued, otherwise the realized rate, which is a lower bound.
        var rated = sessions.Where(session => session.ExpectedCopperPerHour is not null || session.RealizedCopperPerHour is not null).ToArray();
        long[] rates = [.. rated.Select(session => (session.ExpectedCopperPerHour ?? session.RealizedCopperPerHour)!.Value).Order()];
        long[] realized = [.. sessions.Select(session => session.RealizedCopperPerHour).OfType<long>().Order()];
        var median = Quantile(rates, 0.5);
        var low = rates.Length >= 3 ? Quantile(rates, 0.25) : null;
        var paceRange = rates.Length >= MinimumPaceRangeSessions
            ? new FarmRoutePaceRange(low!.Value, median!.Value, Quantile(rates, 0.75)!.Value)
            : null;
        var estimate = median is null
            ? route.PriorCopperPerHour
            : (long)Math.Round(((PriorWeight * (decimal)route.PriorCopperPerHour) + (rates.Length * (decimal)median.Value)) / (PriorWeight + rates.Length));

        return new(
            0,
            route.Id,
            route.Name,
            route.Activity,
            route.Area,
            route.RequiredLevel,
            route.EstimatedMinutes,
            route.Risks,
            route.PriorCopperPerHour,
            route.PriorSource,
            estimate,
            ConfidenceFor(rates.Length),
            rates.Length,
            median,
            low,
            rates.Length == 0 ? null : rates[^1],
            Quantile(realized, 0.5),
            sessions.Count(session => session.UnpricedLootLines > 0),
            sessions.Length == 0 ? null : sessions.Max(session => session.EndedAt),
            FarmRouteCatalog.Version,
            true,
            rated.Min(session => (DateTimeOffset?)session.StartedAt),
            rated.Max(session => session.EndedAt),
            [.. StatedDefaultsOf(rates.Length, rated.Any(session => session.ExpectedCopperPerHour is null))])
        {
            RiskNote = route.RiskNote,
            PaceRange = paceRange
        };
    }

    static FarmRankingConfidence ConfidenceFor(int samples) => samples switch
    {
        0 => FarmRankingConfidence.PriorOnly,
        < 3 => FarmRankingConfidence.Experimental,
        < 6 => FarmRankingConfidence.Low,
        _ => FarmRankingConfidence.Moderate
    };

    // Linear interpolation at zero-based position (sample count - 1) × quantile, rounded to whole copper.
    static long? Quantile(long[] ascending, double quantile)
    {
        if (ascending.Length == 0)
        {
            return null;
        }

        var position = (ascending.Length - 1) * quantile;
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        return (long)Math.Round(ascending[lower] + ((ascending[upper] - ascending[lower]) * (position - lower)));
    }
}
