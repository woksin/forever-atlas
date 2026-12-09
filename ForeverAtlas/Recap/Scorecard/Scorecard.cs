using System.Reactive.Linq;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Today.Planning;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Today.Sessions.LinkingFarmSession;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Recap.Scorecard;

/// <summary>
/// One week of saved Today farm estimates beside the finished farm sessions the player linked to them.
/// The estimate is the saved midpoint. The outcome runs from recorded net cash to cash plus the estimate of
/// unsold loot; the upper end is null while any unsold loot is unpriced. Rates and percentages are null
/// below the minimum sample.
/// </summary>
public record AdviceWeek(
    string WeekStart,
    int Pairs,
    bool HasEnoughEvidence,
    long EstimatedCopper,
    int PlannedMinutes,
    long RealizedCashCopper,
    long? RealizedWithLootCopper,
    long ActiveSeconds,
    long? EstimatedCopperPerHour,
    long? RealizedCopperPerHour,
    long? RealizedWithLootCopperPerHour,
    int? LowPercent,
    int? HighPercent);

/// <summary>
/// One week of farm loot sales beside what the same units were valued at when their session ended.
/// The percentages are null below the minimum sample.
/// </summary>
public record LootWeek(
    string WeekStart,
    int Sales,
    bool HasEnoughEvidence,
    long EstimatedCopper,
    long RealizedCopper,
    int? Percent,
    int? LowestSalePercent,
    int? HighestSalePercent);

/// <summary>
/// Estimates that were saved before their outcome, beside that outcome, per week. It reports only; nothing
/// here feeds back into Today's ranking or the farm route ranking.
/// </summary>
[ReadModel]
public record AdviceScorecard(
    bool IsDemo,
    string TimeZoneId,
    int MinimumSamples,
    int MaximumWeeks,
    int ExcludedPairs,
    IEnumerable<AdviceWeek> Advice,
    IEnumerable<LootWeek> Loot)
{
    public static ISubject<AdviceScorecard> ScorecardForWorkspace(WorkspaceId workspaceId, string? timeZoneId, IReadModels rm)
    {
        var zone = !string.IsNullOrWhiteSpace(timeZoneId) && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var found) ? found : TimeZoneInfo.Utc;
        return WithEvidence(workspaceId, zone, rm).Select(readout => readout.Scorecard).AsLiveQuery();
    }

    internal static IObservable<ScorecardReadout> WithEvidence(WorkspaceId workspaceId, TimeZoneInfo zone, IReadModels rm) =>
        Observable.CombineLatest(
            rm.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted),
            rm.Observe<SavedRecommendation>(row => row.WorkspaceId == workspaceId && row.Kind == ActivityKinds.Farm),
            rm.Observe<SavedFarmSessionLink>(row => row.WorkspaceId == workspaceId),
            rm.Observe<FarmSession>(row => row.WorkspaceId == workspaceId && !row.IsSample && row.State == FarmSessionState.Ended && row.EndedAt != null),
            (workspaces, recommendations, links, sessions) => ScorecardMath.BuildWithEvidence(workspaces.FirstOrDefault(), recommendations, links, sessions, zone));
}

internal sealed record ScorecardReadout(AdviceScorecard Scorecard, IReadOnlyDictionary<string, ScorecardEvidenceTimes> AdviceTimes,
    IReadOnlyDictionary<string, ScorecardEvidenceTimes> LootTimes);

internal readonly record struct ScorecardEvidenceTimes(DateTimeOffset OldestEstimateAt, DateTimeOffset NewestEstimateAt,
    DateTimeOffset OldestOutcomeAt, DateTimeOffset NewestOutcomeAt);

/// <summary>
/// Pairs saved estimates with recorded outcomes and sums them per week. Sums are done here, in copper.
/// </summary>
public static class ScorecardMath
{
    /// <summary>Below this many pairs or sales a week shows its counts but no comparison.</summary>
    public const int MinimumSamples = 3;

    /// <summary>The most recent weeks with evidence that are reported.</summary>
    public const int MaximumWeeks = 12;

    // Matches the journal: below one active minute a per-hour rate is noise.
    const long ShortestRatedSeconds = 60;

    record Pair(DateOnly Week, long Estimated, int Minutes, long Realized, long? WithLoot, long ActiveSeconds,
        DateTimeOffset EstimateAt, DateTimeOffset OutcomeAt);

    record Sale(DateOnly Week, long Estimated, long Realized, DateTimeOffset EstimateAt, DateTimeOffset OutcomeAt);

    public static AdviceScorecard Build(WorkspaceContents? workspace, IEnumerable<SavedRecommendation> recommendations,
        IEnumerable<SavedFarmSessionLink> links, IEnumerable<FarmSession> sessions, TimeZoneInfo zone) =>
        BuildWithEvidence(workspace, recommendations, links, sessions, zone).Scorecard;

    internal static ScorecardReadout BuildWithEvidence(WorkspaceContents? workspace, IEnumerable<SavedRecommendation> recommendations,
        IEnumerable<SavedFarmSessionLink> links, IEnumerable<FarmSession> sessions, TimeZoneInfo zone)
    {
        // Demo workspaces hold invented sessions and plans; they are not evidence about the advice.
        if (workspace is null || workspace.IsDemo)
        {
            return new(new(workspace?.IsDemo ?? false, zone.Id, MinimumSamples, MaximumWeeks, 0, [], []),
                new Dictionary<string, ScorecardEvidenceTimes>(), new Dictionary<string, ScorecardEvidenceTimes>());
        }

        var finished = sessions.Where(session => session is { IsSample: false, State: FarmSessionState.Ended, EndedAt: not null }).ToArray();
        var byId = finished.ToDictionary(session => session.Id);
        var saved = recommendations.ToDictionary(recommendation => recommendation.Id);
        var linked = links.Where(link => saved.ContainsKey(link.Id) && byId.ContainsKey(link.FarmSessionId)).ToArray();
        var pairs = linked.Select(link => PairFor(saved[link.Id], byId[link.FarmSessionId], zone)).OfType<Pair>().ToArray();

        var advice = pairs.GroupBy(pair => pair.Week).OrderByDescending(week => week.Key).Take(MaximumWeeks)
            .Select(week => AdviceWeekFor(week.Key, [.. week])).ToArray();
        var loot = finished.SelectMany(session => SalesFor(session, zone)).GroupBy(sale => sale.Week).OrderByDescending(week => week.Key)
            .Take(MaximumWeeks).Select(week => LootWeekFor(week.Key, [.. week])).ToArray();
        return new(new(false, zone.Id, MinimumSamples, MaximumWeeks, linked.Length - pairs.Length,
                advice.Select(week => week.Row).ToArray(), loot.Select(week => week.Row).ToArray()),
            advice.ToDictionary(week => week.Row.WeekStart, week => week.Times), loot.ToDictionary(week => week.Row.WeekStart, week => week.Times));
    }

    // A pair counts only when the estimate was saved before the session began and the session's cash and time are known.
    static Pair? PairFor(SavedRecommendation recommendation, FarmSession session, TimeZoneInfo zone)
    {
        var view = FarmSessionMath.ToView(session);
        var cashUnknown = session.Source == FarmSessionSource.LootAppraiserReloaded && !session.Cash.Any();
        if (recommendation.ExpectedCopper is not { } expected || recommendation.Minutes <= 0 || recommendation.EvaluatedAt > session.StartedAt ||
            cashUnknown || view.ActiveSeconds is not { } active || active < ShortestRatedSeconds)
        {
            return null;
        }

        long? withLoot = view.UnpricedLootLines == 0 ? view.RealizedNetCopper + (view.ProvisionalLootCopper ?? 0) : null;
        return new(WeekOf(session.EndedAt!.Value, zone), expected, recommendation.Minutes, view.RealizedNetCopper, withLoot, active,
            recommendation.EvaluatedAt, session.EndedAt.Value);
    }

    // Only units sold after the end-of-session valuation: the estimate has to precede the sale it is compared with.
    static IEnumerable<Sale> SalesFor(FarmSession session, TimeZoneInfo zone) =>
        session.ValuationAtEnd is not { } atEnd
            ? []
            : session.Cash
                .Where(line => line is { Kind: FarmCashKind.Sale, ItemId: not null, Quantity: > 0 } && line.At >= atEnd.ValuedAt)
                .Select(line => FarmSessionMath.UnitEstimate(line.ItemId!.Value, atEnd.Valuation).Unit is { } unit and > 0
                    ? new Sale(WeekOf(line.At, zone), unit * line.Quantity!.Value, line.Amount.Value, atEnd.ValuedAt, line.At)
                    : null)
                .OfType<Sale>();

    static (AdviceWeek Row, ScorecardEvidenceTimes Times) AdviceWeekFor(DateOnly week, Pair[] pairs)
    {
        var enough = pairs.Length >= MinimumSamples;
        var estimated = pairs.Sum(pair => pair.Estimated);
        var minutes = pairs.Sum(pair => pair.Minutes);
        var realized = pairs.Sum(pair => pair.Realized);
        long? withLoot = pairs.All(pair => pair.WithLoot is not null) ? pairs.Sum(pair => pair.WithLoot!.Value) : null;
        var seconds = pairs.Sum(pair => pair.ActiveSeconds);
        long? estimatedRate = enough ? PerHour(estimated, minutes * 60L) : null;
        long? realizedRate = enough ? PerHour(realized, seconds) : null;
        long? withLootRate = enough && withLoot is { } high ? PerHour(high, seconds) : null;
        return (new(Label(week), pairs.Length, enough, estimated, minutes, realized, withLoot, seconds, estimatedRate, realizedRate, withLootRate,
                Percent(realizedRate, estimatedRate), Percent(withLootRate, estimatedRate)),
            new(pairs.Min(pair => pair.EstimateAt), pairs.Max(pair => pair.EstimateAt), pairs.Min(pair => pair.OutcomeAt), pairs.Max(pair => pair.OutcomeAt)));
    }

    static (LootWeek Row, ScorecardEvidenceTimes Times) LootWeekFor(DateOnly week, Sale[] sales)
    {
        var enough = sales.Length >= MinimumSamples;
        var estimated = sales.Sum(sale => sale.Estimated);
        var realized = sales.Sum(sale => sale.Realized);
        var each = sales.Select(sale => Percent(sale.Realized, sale.Estimated)).OfType<int>().ToArray();
        return (new(Label(week), sales.Length, enough, estimated, realized, enough ? Percent(realized, estimated) : null,
                enough && each.Length > 0 ? each.Min() : null, enough && each.Length > 0 ? each.Max() : null),
            new(sales.Min(sale => sale.EstimateAt), sales.Max(sale => sale.EstimateAt), sales.Min(sale => sale.OutcomeAt), sales.Max(sale => sale.OutcomeAt)));
    }

    static long PerHour(long copper, long seconds) => (long)Math.Round(copper * 3600m / seconds);

    // A percentage of a zero or negative estimate says nothing, so it stays unknown.
    static int? Percent(long? outcome, long? estimate) =>
        outcome is { } actual && estimate is { } expected and > 0
            ? (int)Math.Clamp(Math.Round(actual * 100m / expected), int.MinValue, int.MaxValue)
            : null;

    static DateOnly WeekOf(DateTimeOffset at, TimeZoneInfo zone)
    {
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);
        return day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
    }

    static string Label(DateOnly week) => week.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
}
