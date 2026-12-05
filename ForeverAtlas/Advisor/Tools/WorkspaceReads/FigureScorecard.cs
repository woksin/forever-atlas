using System.Globalization;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Recap.Scorecard;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    async Task<FigureExplanation> ExplainScorecard(WorkspaceToolScope scope, FigureId figure, DateTimeOffset asOf, CancellationToken token)
    {
        var id = figure.Value;
        var readout = await First(AdviceScorecard.WithEvidence(scope.WorkspaceId, figure.TimeZone!, _models), token);
        var week = figure.Week.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var scorecard = readout.Scorecard;
        if (figure.Kind == FigureKind.ScorecardAdvice && scorecard.Advice.SingleOrDefault(row => row.WeekStart == week) is { } advice)
        {
            var times = readout.AdviceTimes[week];
            return ScorecardExplanation(id, asOf, scorecard, advice, advice.HasEnoughEvidence && advice.LowPercent.HasValue, times,
                "Saved Today farm estimate", "Linked, finished farm session journal",
                ["The saved estimate must precede the session. Estimated rates use planned time; recorded rates use active time.",
                    "The low outcome uses recorded cash; the high outcome adds unsold loot valued by a saved reference table and is absent if any loot was unpriced."]);
        }

        if (figure.Kind == FigureKind.ScorecardLoot && scorecard.Loot.SingleOrDefault(row => row.WeekStart == week) is { } loot)
        {
            var times = readout.LootTimes[week];
            return ScorecardExplanation(id, asOf, scorecard, loot, loot.HasEnoughEvidence && loot.Percent.HasValue, times,
                "Saved session-end reference-table valuation", "Recorded farm loot sales",
                ["Counts only recorded sales of units with a positive session-end reference-table estimate saved before the sale.",
                    "The weekly percentage compares total recorded proceeds with the total of those saved estimates, not current market prices."]);
        }

        return UnknownFigure(id, asOf, NoFigure);
    }

    static FigureExplanation ScorecardExplanation(string id, DateTimeOffset asOf, AdviceScorecard scorecard, object row, bool known,
        ScorecardEvidenceTimes times, string estimateSource, string outcomeSource, string[] assumptions) =>
        new(id, known ? Knowledge.Known : Knowledge.Unknown, known ? null : "Too few samples or no positive estimate to compare.",
            asOf, scorecard.IsDemo, new { scorecard.TimeZoneId, scorecard.MinimumSamples, Row = row },
            [SourceAge(estimateSource, asOf, times.OldestEstimateAt, times.NewestEstimateAt),
                SourceAge(outcomeSource, asOf, times.OldestOutcomeAt, times.NewestOutcomeAt)],
            [.. assumptions, "Weeks start Monday in the requested time zone. Demo evidence is excluded."]);
}
