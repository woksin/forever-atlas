using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Goals.Gold.Closing;
using ForeverAtlas.Goals.Gold.Setting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Ledger.Trades;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Goals.Gold.Progress;

/// <summary>
/// One gold goal as the player stated it.
/// </summary>
public record GoldGoal(
    GoldGoalId Id,
    string Name,
    long TargetCopper,
    CharacterId? CharacterId,
    DateTimeOffset? Deadline,
    int PaceWindowDays,
    int? DailyMinutes,
    DateTimeOffset SetAt);

/// <summary>
/// The open gold goals of a workspace. Keyed by the workspace's event source; holds only what the player stated.
/// Progress is never stored here: it depends on observed gold, the ledger and the clock, and is composed on read.
/// </summary>
[ReadModel]
public partial record GoldGoalBook(WorkspaceId Id, GoldGoal[] Goals, bool IsDeleted)
{
    public const int MaximumGoals = 50;
    public const int MaximumNameLength = 80;
    public const int MinimumPaceWindowDays = 1;
    public const int MaximumPaceWindowDays = 90;

    // An upper bound for input sanity only; it is not a game gold cap, which is unverified for Forever.
    public const long MaximumTargetCopper = 100_000_000_000_000;

    public static GoldGoalBook Reduce(WorkspaceCreated created, GoldGoalBook? current, EventContext context) =>
        current ?? Empty(context);

    public static GoldGoalBook Reduce(GoldGoalSet set, GoldGoalBook? current, EventContext context)
    {
        var book = current ?? Empty(context);
        var goal = new GoldGoal(set.GoalId, set.Name, set.TargetCopper, set.CharacterId, set.Deadline, set.PaceWindowDays, set.DailyMinutes, context.Occurred);
        return book with
        {
            Goals = book.Find(set.GoalId) is null
                ? [.. book.Goals, goal]
                : [.. book.Goals.Select(existing => existing.Id == set.GoalId ? goal with { SetAt = existing.SetAt } : existing)]
        };
    }

    public static GoldGoalBook Reduce(GoldGoalClosed closed, GoldGoalBook? current, EventContext context) =>
        current is null ? Empty(context) : current with { Goals = [.. current.Goals.Where(goal => goal.Id != closed.GoalId)] };

    public static GoldGoalBook Reduce(WorkspaceDeleted deleted, GoldGoalBook? current, EventContext context) =>
        (current ?? Empty(context)) with { Goals = [], IsDeleted = true };

    internal GoldGoal? Find(GoldGoalId id) => Goals.FirstOrDefault(goal => goal.Id == id);

    static GoldGoalBook Empty(EventContext context) => new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), [], false);
}

/// <summary>
/// A separate estimate from the realized hourly rates of ended, non-sample farm sessions in scope.
/// </summary>
public record GoldGoalFarmEstimate(int SessionCount, long MedianRealizedCopperPerHour, decimal? ActiveHoursToTarget);

/// <summary>
/// Where one gold goal stands. Observed gold is the sum of the last observed coin of the characters in scope; a
/// character whose coin was never observed is counted in <see cref="UnobservedCharacters"/> and adds nothing, so
/// the sum is then a lower bound. Pace is the realized ledger net inside the goal's window divided by its days;
/// it is null when the window holds no counted cash flow. Unknown stays null, never zero.
/// </summary>
public record GoldGoalProgress(
    GoldGoalId GoalId,
    string Name,
    long TargetCopper,
    CharacterId? CharacterId,
    DateTimeOffset? Deadline,
    int PaceWindowDays,
    int? DailyMinutes,
    GoldGoalStatus Status,
    long? ObservedCopper,
    int UnobservedCharacters,
    DateTimeOffset? OldestGoldObservedAt,
    bool CharacterMissing,
    long? RemainingCopper,
    int PaceCashFlows,
    long? PaceCopperPerDay,
    DateTimeOffset? ProjectedAt,
    long? RequiredCopperPerDay,
    long? RequiredCopperPerHour)
{
    public GoldGoalFarmEstimate? FarmEstimate { get; init; }
}

/// <summary>
/// The gold goals of a workspace evaluated at the moment of reading, against gold observed by imports and the
/// realized cash flows of the ledger. A projection is arithmetic on recorded history, not a forecast of prices.
/// </summary>
[ReadModel]
public record GoldGoalOverview(
    WorkspaceId WorkspaceId,
    IEnumerable<GoldGoalProgress> Goals,
    long? ObservedAccountCopper,
    int CharactersInWorkspace,
    int UnobservedCharacters,
    bool ContainsDemoData,
    DateTimeOffset EvaluatedAt)
{
    // The pace window and the days to a deadline move with the clock without any new fact.
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(5);

    public static ISubject<IEnumerable<GoldGoalOverview>> GoldGoalsInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock, GameRuleset? ruleset = null) =>
        Observable.CombineLatest(
                rm.Observe<GoldGoalBook>(book => book.Id == workspaceId && !book.IsDeleted),
                PinnedSections.Observe(workspaceId, rm),
                rm.Observe<LedgerEntry>(entry => entry.WorkspaceId == workspaceId),
                rm.Observe<FarmSession>(session => session.WorkspaceId == workspaceId),
                rm.Observe<PositionCashFlows>(flows => flows.WorkspaceId == workspaceId),
                rm.Observe<LedgerReconciliation>(reconciliation => reconciliation.WorkspaceId == workspaceId),
                rm.Observe<AuctionMailOutcome>(outcome => outcome.WorkspaceId == workspaceId),
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (books, characters, entries, sessions, trades, reconciliation, auctionMail, _) =>
                {
                    var farmSessions = sessions.Select(FarmSessionMath.ToView).ToArray();
                    var counted = GoldGoalMath.CountedLedgerLines(entries, farmSessions, trades, reconciliation.FirstOrDefault(), auctionMail);
                    var now = clock.GetUtcNow();
                    var overview = GoldGoalMath.Evaluate(workspaceId, books.FirstOrDefault(), [.. characters], counted, now, ruleset);
                    return (IEnumerable<GoldGoalOverview>)[overview with
                    {
                        Goals = [.. overview.Goals.Select(goal => goal with { FarmEstimate = GoldGoalMath.EstimateFarmRate(goal, farmSessions, now) })]
                    }];
                })
            .AsLiveQuery();

    internal static async Task<CharacterId?[]> BehindGoalScopes(
        WorkspaceId workspaceId, IReadModels rm, IEnumerable<LedgerEntry> entries, IEnumerable<FarmSessionView> sessions, DateTimeOffset now)
    {
        var book = (await rm.Current<GoldGoalBook>(book => book.Id == workspaceId && !book.IsDeleted)).FirstOrDefault();
        var datedGoals = book?.Goals.Where(goal => goal.Deadline > now).ToArray();
        if (datedGoals is not { Length: > 0 }) return [];

        var characters = await PinnedSections.Current(workspaceId, rm);
        var trades = await rm.Current<PositionCashFlows>(flows => flows.WorkspaceId == workspaceId);
        var reconciliation = (await rm.Current<LedgerReconciliation>(state => state.WorkspaceId == workspaceId)).FirstOrDefault();
        var mail = await rm.Current<AuctionMailOutcome>(outcome => outcome.WorkspaceId == workspaceId);
        var counted = GoldGoalMath.CountedLedgerLines(entries, sessions, trades, reconciliation, mail);
        return [.. datedGoals
            .Select(goal => GoldGoalMath.Evaluate(goal, characters, counted, now))
            .Where(goal => goal is { Status: GoldGoalStatus.Behind, UnobservedCharacters: 0 })
            .Select(goal => goal.CharacterId)
            .Distinct()];
    }
}

/// <summary>
/// Evaluates gold goals. Sums, rates and dates are computed here, in copper, never in the client.
/// </summary>
public static class GoldGoalMath
{
    // A projection further out than this says nothing useful and is left unknown.
    const int MaximumProjectedDays = 3650;

    public static GoldGoalOverview Evaluate(
        WorkspaceId workspaceId,
        GoldGoalBook? book,
        IReadOnlyCollection<CharacterDirectoryEntry> characters,
        IReadOnlyCollection<LedgerLine> countedLines,
        DateTimeOffset now,
        GameRuleset? ruleset = null)
    {
        if (ruleset is not null)
            characters = [.. characters.Where(character => string.Equals(character.Ruleset.Value, ruleset.Value, StringComparison.OrdinalIgnoreCase))];
        var account = Observed(characters);
        var goals = book?.Goals ?? [];
        if (ruleset is not null)
        {
            // Account-wide goals have no ruleset of their own and retain their original scope under All rulesets.
            var ids = characters.Select(character => character.Id).ToHashSet();
            goals = [.. goals.Where(goal => goal.CharacterId is { } id && ids.Contains(id))];
        }
        return new(
            workspaceId,
            [.. goals.OrderBy(goal => goal.SetAt).Select(goal => Evaluate(goal, characters, countedLines, now))],
            account.Copper,
            characters.Count,
            account.Unobserved,
            characters.Any(character => character.IsDemo),
            now);
    }

    public static GoldGoalProgress Evaluate(
        GoldGoal goal,
        IReadOnlyCollection<CharacterDirectoryEntry> characters,
        IReadOnlyCollection<LedgerLine> countedLines,
        DateTimeOffset now)
    {
        CharacterDirectoryEntry[] scope = goal.CharacterId is null
            ? [.. characters]
            : [.. characters.Where(character => character.Id == goal.CharacterId)];
        var observed = Observed(scope);
        long? remaining = observed.Copper is null ? null : Math.Max(0, goal.TargetCopper - observed.Copper.Value);

        var windowStart = now - TimeSpan.FromDays(goal.PaceWindowDays);
        var inWindow = countedLines
            .Where(line => line.At > windowStart && line.At <= now && (goal.CharacterId is null || line.CharacterId == goal.CharacterId))
            .ToArray();

        // No recorded cash flow means the pace is unknown, not zero.
        long? pacePerDay = inWindow.Length == 0 ? null : inWindow.Sum(line => line.SignedCopper) / goal.PaceWindowDays;

        var projectedAt = ProjectedAt(remaining, pacePerDay, now);
        var required = Required(goal, remaining, now);

        return new(
            goal.Id,
            goal.Name,
            goal.TargetCopper,
            goal.CharacterId,
            goal.Deadline,
            goal.PaceWindowDays,
            goal.DailyMinutes,
            Status(goal, remaining, pacePerDay, projectedAt, now),
            observed.Copper,
            observed.Unobserved,
            observed.OldestAt,
            goal.CharacterId is not null && scope.Length == 0,
            remaining,
            inWindow.Length,
            pacePerDay,
            projectedAt,
            required.PerDay,
            required.PerHour);
    }

    // The same counted, non-sample lines the ledger totals are built from.
    internal static LedgerLine[] CountedLedgerLines(
        IEnumerable<LedgerEntry> entries,
        IEnumerable<FarmSessionView> sessions,
        IEnumerable<PositionCashFlows> trades,
        LedgerReconciliation? reconciliation,
        IEnumerable<AuctionMailOutcome> auctionMail) =>
        [.. LedgerMath.Lines(entries, sessions, trades, reconciliation, auctionMail)
            .Where(line => !line.IsSample && line.Status == LedgerLineStatus.Counted)];

    internal static GoldGoalFarmEstimate? EstimateFarmRate(GoldGoalProgress goal, IEnumerable<FarmSessionView> sessions, DateTimeOffset now)
    {
        var windowStart = now - TimeSpan.FromDays(goal.PaceWindowDays);
        var rates = sessions
            .Where(session => !session.IsSample && session is { State: FarmSessionState.Ended, EndedAt: { } endedAt } &&
                endedAt > windowStart && endedAt <= now && (goal.CharacterId is null || session.CharacterId == goal.CharacterId))
            .Select(session => session.RealizedCopperPerHour)
            .OfType<long>()
            .Order()
            .ToArray();
        if (rates.Length == 0) return null;

        var median = (long)Math.Round(((decimal)rates[(rates.Length - 1) / 2] + rates[rates.Length / 2]) / 2);
        decimal? hours = median > 0 && goal.RemainingCopper is > 0
            ? Math.Ceiling(goal.RemainingCopper.Value * 10m / median) / 10m
            : null;
        return new(rates.Length, median, hours);
    }

    // Whole days, rounded up, until the remainder is covered at the recorded pace.
    static DateTimeOffset? ProjectedAt(long? remaining, long? pacePerDay, DateTimeOffset now)
    {
        if (remaining is null or <= 0 || pacePerDay is null or <= 0) return null;
        var days = ((remaining.Value - 1) / pacePerDay.Value) + 1;
        return days <= MaximumProjectedDays ? now.AddDays(days) : null;
    }

    // What the deadline asks for: the remainder over the days left, and per hour of the stated daily play time.
    static (long? PerDay, long? PerHour) Required(GoldGoal goal, long? remaining, DateTimeOffset now)
    {
        if (remaining is null or <= 0 || goal.Deadline is null || goal.Deadline <= now) return (null, null);
        var daysLeft = Math.Max(1, (long)Math.Ceiling((goal.Deadline.Value - now).TotalDays));
        var perDay = ((remaining.Value - 1) / daysLeft) + 1;
        return (perDay, goal.DailyMinutes is > 0 ? (((perDay * 60) - 1) / goal.DailyMinutes.Value) + 1 : null);
    }

    static GoldGoalStatus Status(GoldGoal goal, long? remaining, long? pacePerDay, DateTimeOffset? projectedAt, DateTimeOffset now)
    {
        if (remaining is null) return GoldGoalStatus.Unknown;
        if (remaining == 0) return GoldGoalStatus.Reached;
        if (goal.Deadline <= now) return GoldGoalStatus.Overdue;
        if (pacePerDay is null or <= 0) return GoldGoalStatus.NoPace;
        if (goal.Deadline is null) return GoldGoalStatus.Projected;
        return projectedAt <= goal.Deadline ? GoldGoalStatus.OnTrack : GoldGoalStatus.Behind;
    }

    static (long? Copper, int Unobserved, DateTimeOffset? OldestAt) Observed(IReadOnlyCollection<CharacterDirectoryEntry> scope)
    {
        var known = scope.Where(character => character.CurrencyCopper is not null).ToArray();
        return (
            known.Length == 0 ? null : known.Sum(character => character.CurrencyCopper!.Value),
            scope.Count - known.Length,
            known.Length == 0 ? null : known.Min(character => character.CurrencyObservedAt));
    }
}
