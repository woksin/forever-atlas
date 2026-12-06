using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Goals.Gold.Feasibility;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    async Task<FigureExplanation> ExplainFeasibility(WorkspaceToolScope scope, FigureId figure, DateTimeOffset asOf, CancellationToken token)
    {
        var id = figure.Value;
        var workspaceId = scope.WorkspaceId;
        if (await _models.GetInstanceById<WorkspaceContents>(workspaceId.Value).WaitAsync(token) is not { IsDeleted: false } workspace || workspace.Id != workspaceId)
            return UnknownFigure(id, asOf, NoFigure);
        var books = await First(_models.Observe<GoldGoalBook>(book => book.Id == workspaceId && !book.IsDeleted), token);
        var goal = books.FirstOrDefault()?.Find(new(figure.EntityId));
        if (goal?.Deadline is not { } deadline || deadline <= asOf) return UnknownFigure(id, asOf, NoFigure);

        var (characters, sessions, ledger) = await GoldGoalFeasibility.ReadPaceInputs(workspaceId, _models).WaitAsync(token);
        var progress = GoldGoalMath.Evaluate(goal, characters, ledger, asOf);
        if (progress.RemainingCopper == 0) return UnknownFigure(id, asOf, NoFigure);
        var basis = new FeasibilityInputs(goal, progress, workspace.IsDemo || characters.Any(character => character.IsDemo));
        return figure.Kind == FigureKind.LedgerPace
            ? ExplainLedgerPace(id, basis, ledger, asOf)
            : ExplainFarmRate(id, basis, sessions, asOf);
    }

    static FigureExplanation ExplainLedgerPace(string id, FeasibilityInputs basis, LedgerLine[] ledger, DateTimeOffset asOf)
    {
        var required = basis.Progress.RequiredCopperPerDay;
        var pace = GoldFeasibilityMath.LedgerPace(basis.Goal, ledger, asOf);
        var (verdict, shortfallLow, shortfallHigh) = GoldFeasibilityMath.Verdict(required, pace);
        var known = verdict != GoldFeasibilityVerdict.Unknown;
        var history = GoldFeasibilityMath.LedgerHistory(basis.Goal, ledger, asOf).ToArray();
        var totals = pace.Windows.Select(window => new { window.Days, NetCopper = history.Where(line => line.At > asOf.AddDays(-window.Days))
            .Sum(line => line.SignedCopper) }).ToArray();
        return new(id, known ? Knowledge.Known : Knowledge.Unknown, known ? null : "Insufficient dated gold or ledger evidence for a verdict.", asOf, basis.IsDemo,
            new { Goal = basis.Target, LedgerPace = pace, WindowTotals = totals, Verdict = verdict.ToString(),
                ShortfallLowCopperPerDay = shortfallLow, ShortfallHighCopperPerDay = shortfallHigh },
            [.. basis.Sources(asOf), SourceAge("Counted ledger cash flows", asOf, history.Select(line => (DateTimeOffset?)line.At))],
            ["Net cash per day uses fully covered 7-, 14-, and 30-day windows with enough counted flows. Sample and duplicate flows are excluded.",
                "Compare that range with the gold still required per day. Farm cash is already in the ledger; do not add the farm-rate or stock figure."]);
    }

    static FigureExplanation ExplainFarmRate(string id, FeasibilityInputs basis, FarmSessionView[] sessions, DateTimeOffset asOf)
    {
        var farm = GoldFeasibilityMath.FarmRates(basis.Goal, sessions, basis.Progress.RequiredCopperPerDay, asOf);
        var rated = GoldFeasibilityMath.RatedSessions(basis.Goal, sessions, asOf).ToArray();
        var recent = rated.OrderByDescending(session => session.EndedAt).ThenBy(session => session.Id.Value).Take(PageSize)
            .Select(session => new { session.EndedAt, session.ActiveSeconds, session.RealizedNetCopper, session.RealizedCopperPerHour }).ToArray();
        var known = farm.MedianCopperPerHour.HasValue;
        return new(id, known ? Knowledge.Known : Knowledge.Unknown, known ? null : "Not enough finished sessions with a recorded cash rate.", asOf, basis.IsDemo,
            new { Goal = basis.Target, Farm = farm, MostRecentSamples = recent, HasMoreSamples = rated.Length > recent.Length },
            [.. basis.Sources(asOf), SourceAge("Farm session journal (finished, non-sample sessions)", asOf, rated.Select(session => session.EndedAt))],
            ["Rates use realized net cash per active hour, not unsold loot. The range is the observed minimum to maximum, not a forecast. Only the most recent samples are shown.",
                "Hours per day divide required daily gold by a positive observed rate; unknown gold or a non-positive rate leaves the corresponding bound unknown."]);
    }

    sealed record FeasibilityInputs(GoldGoal Goal, GoldGoalProgress Progress, bool IsDemo)
    {
        internal FeasibilityTarget Target => new(Goal.TargetCopper, Goal.Deadline, Progress.ObservedCopper, Progress.UnobservedCharacters,
            Progress.RemainingCopper, Progress.RequiredCopperPerDay);

        internal FigureSource[] Sources(DateTimeOffset asOf) =>
            [SourceAge("Stated gold goal (original creation)", asOf, Goal.SetAt), SourceAge("Character gold (oldest observed balance)", asOf, Progress.OldestGoldObservedAt, null)];
    }

    sealed record FeasibilityTarget(long TargetCopper, DateTimeOffset? Deadline, long? ObservedCopper, int UnobservedCharacters,
        long? RemainingCopper, long? RequiredCopperPerDay);
}
