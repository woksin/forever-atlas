using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Ledger.Trades;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Market.Selling.ListingValues;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Goals.Gold.Feasibility;

/// <summary>
/// The realized ledger net per day over one recent window that the recorded history fully covers.
/// </summary>
public record LedgerPaceWindow(int Days, int CashFlows, long NetCopperPerDay);

/// <summary>
/// Realized ledger pace as the range across usable windows. The bounds are null when no window is usable;
/// <see cref="CashFlows"/> and <see cref="HistoryDays"/> then say how much evidence there was.
/// </summary>
public record LedgerPaceEvidence(
    long? LowCopperPerDay,
    long? HighCopperPerDay,
    IEnumerable<LedgerPaceWindow> Windows,
    int CashFlows,
    int HistoryDays,
    int MinimumCashFlows,
    int MinimumHistoryDays);

/// <summary>
/// Realized hourly rates of ended, non-sample farm sessions in scope. Rates are null below the session floor.
/// The hours are what covering the required gold per day by farming alone would take at the observed rates.
/// </summary>
public record FarmRateEvidence(
    int Sessions,
    int MinimumSessions,
    int WindowDays,
    long? LowCopperPerHour,
    long? MedianCopperPerHour,
    long? HighCopperPerHour,
    decimal? LowHoursPerDay,
    decimal? HighHoursPerDay);

/// <summary>
/// Stock the Sell advisor would post or vendor on real evidence. The high bound assumes every stack sells at the
/// proposed price; the low bound counts vendor proceeds and the sell-through adjusted value of stacks with enough
/// sale outcomes (ADR 0147), and nothing for the rest. Bounds are null when there is no such stock.
/// </summary>
public record LiquidStockEvidence(
    int Stacks,
    int VendorStacks,
    int StacksWithOutcomes,
    long? LowCopper,
    long? HighCopper,
    long? RequiredLowCopperPerDay,
    long? RequiredHighCopperPerDay);

/// <summary>
/// Whether a gold goal's deadline looks reachable, evaluated at the moment of reading. The verdict compares the
/// required gold per day with the ledger pace only: farm cash is already inside the ledger and selling stock would
/// arrive there too, so farm rates and liquid stock are shown beside it and never added to it (ADR 0150).
/// Arithmetic on recorded history, not a forecast.
/// </summary>
[ReadModel]
public record GoldGoalFeasibility(
    WorkspaceId WorkspaceId,
    GoldGoalId GoalId,
    DateTimeOffset Deadline,
    int DaysLeft,
    long? RemainingCopper,
    long? RequiredCopperPerDay,
    GoldFeasibilityVerdict Verdict,
    long? ShortfallLowCopperPerDay,
    long? ShortfallHighCopperPerDay,
    LedgerPaceEvidence LedgerPace,
    FarmRateEvidence Farm,
    LiquidStockEvidence Stock,
    bool ContainsDemoData,
    DateTimeOffset EvaluatedAt)
{
    /// <summary>
    /// Feasibility of every open gold goal of the workspace that has a deadline ahead and is not yet reached.
    /// </summary>
    public static async Task<IEnumerable<GoldGoalFeasibility>> FeasibilityOfGoldGoals(
        WorkspaceId workspaceId, IReadModels models, TimeProvider clock, MarketAnalyticsStore analytics)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet ||
            await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace) return [];

        var now = clock.GetUtcNow();
        var book = (await models.Current<GoldGoalBook>(book => book.Id == workspaceId && !book.IsDeleted)).FirstOrDefault();
        var dated = book?.Goals.Where(goal => goal.Deadline > now).OrderBy(goal => goal.SetAt).ToArray();
        if (dated is not { Length: > 0 }) return [];

        var (characters, sessions, counted) = await ReadPaceInputs(workspaceId, models);
        var open = dated
            .Select(goal => (Goal: goal, Progress: GoldGoalMath.Evaluate(goal, characters, counted, now)))
            .Where(entry => entry.Progress.RemainingCopper != 0)
            .ToArray();
        if (open.Length == 0) return [];

        var stock = await GoldFeasibilityMath.LiquidStacks(workspaceId, models, clock, now, analytics);
        var demo = workspace.IsDemo || characters.Any(character => character.IsDemo);
        return [.. open.Select(entry => GoldFeasibilityMath.Evaluate(workspaceId, entry.Goal, entry.Progress, counted, sessions, stock, demo, now))];
    }

    internal static async Task<(CharacterDirectoryEntry[] Characters, FarmSessionView[] Sessions, LedgerLine[] Counted)> ReadPaceInputs(
        WorkspaceId workspaceId, IReadModels models)
    {
        var characters = await PinnedSections.Current(workspaceId, models);
        var sessions = (await models.Current<FarmSession>(session => session.WorkspaceId == workspaceId)).Select(FarmSessionMath.ToView).ToArray();
        var counted = GoldGoalMath.CountedLedgerLines(
            await models.Current<LedgerEntry>(entry => entry.WorkspaceId == workspaceId),
            sessions,
            await models.Current<PositionCashFlows>(flows => flows.WorkspaceId == workspaceId),
            (await models.Current<LedgerReconciliation>(state => state.WorkspaceId == workspaceId)).FirstOrDefault(),
            await models.Current<AuctionMailOutcome>(outcome => outcome.WorkspaceId == workspaceId));
        return (characters, sessions, counted);
    }
}

/// <summary>
/// One stack the Sell advisor would turn into gold: who holds it and the bounds of what it could bring.
/// </summary>
internal sealed record LiquidStack(CharacterId CharacterId, bool IsVendor, bool HasOutcomes, long LowCopper, long HighCopper);

/// <summary>
/// Compares what a deadline asks for with recorded evidence. Sums, rates and ranges are computed here, in copper.
/// </summary>
public static class GoldFeasibilityMath
{
    // Display floors for calling something evidence; they are not game rules.
    public const int MinimumCashFlows = 3;
    public const int MinimumFarmSessions = 3;
    public const int FarmWindowDays = 30;

    static readonly int[] _windows = [7, 14, 30];

    internal static GoldGoalFeasibility Evaluate(
        WorkspaceId workspaceId,
        GoldGoal goal,
        GoldGoalProgress progress,
        IReadOnlyCollection<LedgerLine> countedLines,
        IReadOnlyCollection<FarmSessionView> sessions,
        IReadOnlyCollection<LiquidStack> stock,
        bool containsDemoData,
        DateTimeOffset now)
    {
        var deadline = goal.Deadline!.Value;
        var daysLeft = (int)Math.Max(1, Math.Ceiling((deadline - now).TotalDays));
        var required = progress.RequiredCopperPerDay;
        var pace = LedgerPace(goal, countedLines, now);
        var (verdict, shortLow, shortHigh) = Verdict(required, pace);

        return new(
            workspaceId,
            goal.Id,
            deadline,
            daysLeft,
            progress.RemainingCopper,
            required,
            verdict,
            shortLow,
            shortHigh,
            pace,
            FarmRates(goal, sessions, required, now),
            Liquid(goal, stock, progress.RemainingCopper, daysLeft),
            containsDemoData,
            now);
    }

    // A window counts only when recorded history reaches back past its start. Otherwise days without records would
    // be read as days without income, which is not known.
    internal static LedgerPaceEvidence LedgerPace(GoldGoal goal, IReadOnlyCollection<LedgerLine> countedLines, DateTimeOffset now)
        => LedgerPace(goal.CharacterId, countedLines, now);

    internal static LedgerPaceEvidence LedgerPace(CharacterId? characterId, IReadOnlyCollection<LedgerLine> countedLines, DateTimeOffset now)
    {
        var inScope = LedgerHistory(characterId, countedLines, now).ToArray();
        var longest = now - TimeSpan.FromDays(_windows[^1]);
        var recent = inScope.Count(line => line.At > longest);
        if (inScope.Length == 0) return new(null, null, [], 0, 0, MinimumCashFlows, _windows[0]);

        var earliest = inScope.Min(line => line.At);
        var windows = _windows
            .Select(days => (Days: days, Start: now - TimeSpan.FromDays(days)))
            .Where(window => earliest <= window.Start)
            .Select(window => (window.Days, Lines: inScope.Where(line => line.At > window.Start).ToArray()))
            .Where(window => window.Lines.Length >= MinimumCashFlows)
            .Select(window => new LedgerPaceWindow(window.Days, window.Lines.Length, window.Lines.Sum(line => line.SignedCopper) / window.Days))
            .ToArray();

        return new(
            windows.Length == 0 ? null : windows.Min(window => window.NetCopperPerDay),
            windows.Length == 0 ? null : windows.Max(window => window.NetCopperPerDay),
            windows,
            recent,
            (int)Math.Floor((now - earliest).TotalDays),
            MinimumCashFlows,
            _windows[0]);
    }

    internal static IEnumerable<LedgerLine> LedgerHistory(GoldGoal goal, IEnumerable<LedgerLine> countedLines, DateTimeOffset now) =>
        LedgerHistory(goal.CharacterId, countedLines, now);

    static IEnumerable<LedgerLine> LedgerHistory(CharacterId? characterId, IEnumerable<LedgerLine> countedLines, DateTimeOffset now) =>
        countedLines.Where(line => line.At <= now && (characterId is null || line.CharacterId == characterId));

    internal static (GoldFeasibilityVerdict Verdict, long? ShortfallLow, long? ShortfallHigh) Verdict(long? required, LedgerPaceEvidence pace)
    {
        if (required is not { } need || pace is not { LowCopperPerDay: { } low, HighCopperPerDay: { } high })
            return (GoldFeasibilityVerdict.Unknown, null, null);
        if (low >= need) return (GoldFeasibilityVerdict.OnPace, null, null);
        return high < need
            ? (GoldFeasibilityVerdict.Short, need - high, need - low)
            : (GoldFeasibilityVerdict.Borderline, 0, need - low);
    }

    internal static IEnumerable<FarmSessionView> RatedSessions(GoldGoal goal, IEnumerable<FarmSessionView> sessions, DateTimeOffset now)
    {
        var windowStart = now - TimeSpan.FromDays(FarmWindowDays);
        return sessions.Where(session => !session.IsSample && session is
            { State: FarmSessionState.Ended, EndedAt: { } endedAt, RealizedCopperPerHour: not null } &&
            endedAt > windowStart && endedAt <= now && (goal.CharacterId is null || session.CharacterId == goal.CharacterId));
    }

    internal static FarmRateEvidence FarmRates(GoldGoal goal, IEnumerable<FarmSessionView> sessions, long? required, DateTimeOffset now)
    {
        var rates = RatedSessions(goal, sessions, now).Select(session => session.RealizedCopperPerHour!.Value).Order().ToArray();
        if (rates.Length < MinimumFarmSessions)
            return new(rates.Length, MinimumFarmSessions, FarmWindowDays, null, null, null, null, null);

        var median = (long)Math.Round(((decimal)rates[(rates.Length - 1) / 2] + rates[rates.Length / 2]) / 2);
        return new(
            rates.Length,
            MinimumFarmSessions,
            FarmWindowDays,
            rates[0],
            median,
            rates[^1],
            HoursPerDay(required, rates[^1]),
            HoursPerDay(required, rates[0]));
    }

    // Vendor proceeds are counted in both bounds. A posted stack adds its proceeds scenario to the high bound and,
    // only with enough sale outcomes, its sell-through adjusted value to the low bound.
    internal static LiquidStockEvidence Liquid(GoldGoal goal, IEnumerable<LiquidStack> stock, long? remaining, int daysLeft)
    {
        var stacks = stock.Where(stack => goal.CharacterId is null || stack.CharacterId == goal.CharacterId).ToArray();
        if (stacks.Length == 0) return new(0, 0, 0, null, null, null, null);

        var low = stacks.Sum(stack => stack.LowCopper);
        var high = stacks.Sum(stack => stack.HighCopper);
        return new(
            stacks.Length,
            stacks.Count(stack => stack.IsVendor),
            stacks.Count(stack => stack.HasOutcomes),
            low,
            high,
            PerDay(remaining - high, daysLeft),
            PerDay(remaining - low, daysLeft));
    }

    // Fixture quotes are excluded, and the listing estimate itself refuses demo workspaces and sample outcomes.
    internal static async Task<LiquidStack[]> LiquidStacks(
        WorkspaceId workspaceId, IReadModels models, TimeProvider clock, DateTimeOffset now, MarketAnalyticsStore? analytics)
    {
        var rows = (await SellAdvice.Calculate(workspaceId, null, models, clock, allowFixture: false))
            .Where(row => row.Decision switch
            {
                SellDecision.Vendor => row.ProceedsCopper is > 0,
                SellDecision.Post => row is { Auction.IsFixture: false } && (row.ProceedsCopper ?? row.AfterCutCopper) is > 0,
                _ => false
            })
            .ToArray();
        var estimates = await ListingValueCalculator.ForQuotes(workspaceId, [.. rows.Select(SellAdvice.ListingQuoteFor)], models, now, analytics);

        return [.. rows.Select((row, index) =>
        {
            var high = (row.ProceedsCopper ?? row.AfterCutCopper)!.Value;
            if (row.Decision == SellDecision.Vendor) return new LiquidStack(row.CharacterId, true, false, high, high);
            return estimates[index]?.ExpectedCopper is { } expected
                ? new LiquidStack(row.CharacterId, false, true, Math.Clamp((long)decimal.Floor(expected), 0, high), high)
                : new LiquidStack(row.CharacterId, false, false, 0, high);
        })];
    }

    static decimal? HoursPerDay(long? required, long copperPerHour) =>
        required is > 0 && copperPerHour > 0 ? Math.Ceiling(required.Value * 10m / copperPerHour) / 10m : null;

    static long? PerDay(long? remaining, int daysLeft) =>
        remaining is null ? null : remaining <= 0 ? 0 : ((remaining.Value - 1) / daysLeft) + 1;
}
