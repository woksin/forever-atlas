using ForeverAtlas.Goals.Gold;
using ForeverAtlas.Goals.Gold.Feasibility;
using ForeverAtlas.Goals.Gold.Progress;

namespace ForeverAtlas.Goals.Tree.Pace;

internal static class GoalPaceCalculation
{
    internal static bool Supports(AccountGoal goal) => goal.MarkedDoneAt is null &&
        (goal.Target.NeedsOwner || goal.Target.Measure == GoalMeasure.Gold);

    internal static IEnumerable<GoalPace> Evaluate(IEnumerable<AccountGoal> goals, GoalPaceEvidence evidence, DateTimeOffset now)
    {
        var characters = new CharacterGoalPace(evidence, now);
        return [.. goals.Where(Supports).Select(goal => goal.Target.Measure == GoalMeasure.Gold
            ? Gold(goal, evidence, now)
            : AllOwners(goal, characters, now)).OfType<GoalPace>()];
    }

    static GoalPace? AllOwners(AccountGoal goal, CharacterGoalPace characters, DateTimeOffset now)
    {
        var estimates = goal.Owners.Select(owner => characters.Estimate(goal, owner)).ToArray();
        var unavailable = estimates.FirstOrDefault(estimate => estimate.Reason != GoalPaceReason.None);
        if (unavailable is not null) return Unknown(goal, unavailable.Reason);
        if (estimates.Length == 0) return Unknown(goal, GoalPaceReason.MissingObservation);

        var pending = estimates.Where(estimate => estimate.Remaining > 0).ToArray();
        if (pending.Length == 0) return null;
        return pending.Any(estimate => estimate.Rate is not > 0)
            ? Unknown(goal, GoalPaceReason.InsufficientHistory)
            : CompareOwnerPace(goal, pending, now);
    }

    static GoalPace CompareOwnerPace(AccountGoal goal, OwnerPace[] pending, DateTimeOffset now)
    {
        // Everyone has to finish. Compare the slowest finish to the deadline, and take the last owner on each date bound.
        var limiting = pending.MaxBy(estimate => estimate.Remaining / estimate.Rate)!;
        var daysLeft = (goal.Deadline - now)?.TotalDays;
        var needed = daysLeft is > 0 ? limiting.Remaining / daysLeft : null;
        var (state, reason) = goal.Deadline switch
        {
            null => (GoalPaceState.Projected, GoalPaceReason.None),
            { } deadline when deadline <= now => (GoalPaceState.Behind, GoalPaceReason.DeadlinePassed),
            _ when limiting.Rate >= needed => (GoalPaceState.OnTrack, GoalPaceReason.None),
            _ => (GoalPaceState.Behind, GoalPaceReason.None)
        };
        var earliest = pending.Any(estimate => estimate.From is null) ? null : pending.Max(estimate => estimate.From);
        var latest = pending.Any(estimate => estimate.To is null) ? null : pending.Max(estimate => estimate.To);
        return new(goal.Id, state, needed, limiting.Rate, earliest, latest, reason);
    }

    static GoalPace? Gold(AccountGoal goal, GoalPaceEvidence evidence, DateTimeOffset now)
    {
        if (goal.Target.GoldGoalId is not { } id || evidence.Gold.Book?.Find(new GoldGoalId(id)) is not { } linked)
            return Unknown(goal, GoalPaceReason.MissingObservation);

        // The tree's own deadline may differ from the linked Ledger goal's deadline.
        var target = linked with { Deadline = goal.Deadline };
        var progress = GoldGoalMath.Evaluate(target, evidence.Directory, evidence.Gold.Counted, now);
        if (progress.RemainingCopper == 0) return null;
        if (progress.RemainingCopper is not { } remaining || progress.UnobservedCharacters > 0)
            return Unknown(goal, GoalPaceReason.MissingObservation);

        return CompareGoldPace(goal, remaining, progress.RequiredCopperPerDay, GoldFeasibilityMath.LedgerPace(target, evidence.Gold.Counted, now), now);
    }

    static GoalPace CompareGoldPace(AccountGoal goal, long remaining, long? needed, LedgerPaceEvidence pace, DateTimeOffset now)
    {
        var from = Project(now, remaining, pace.HighCopperPerDay);
        var to = Project(now, remaining, pace.LowCopperPerDay);
        var (verdict, _, _) = GoldFeasibilityMath.Verdict(needed, pace);
        return verdict switch
        {
            GoldFeasibilityVerdict.OnPace => new(goal.Id, GoalPaceState.OnTrack, needed, pace.LowCopperPerDay, from, to, GoalPaceReason.None),
            GoldFeasibilityVerdict.Short => new(goal.Id, GoalPaceState.Behind, needed, pace.HighCopperPerDay, from, to, GoalPaceReason.None),
            GoldFeasibilityVerdict.Borderline => new(goal.Id, GoalPaceState.Unknown, needed, null, from, to, GoalPaceReason.RangeCrossesDeadline),
            _ when goal.Deadline <= now && pace.HighCopperPerDay is not null =>
                new(goal.Id, GoalPaceState.Behind, null, pace.HighCopperPerDay, from, to, GoalPaceReason.DeadlinePassed),
            _ when goal.Deadline is null && from is not null =>
                new(goal.Id, GoalPaceState.Projected, null, null, from, to, GoalPaceReason.None),
            _ => Unknown(goal, GoalPaceReason.InsufficientHistory)
        };
    }

    static GoalPace Unknown(AccountGoal goal, GoalPaceReason reason) => new(goal.Id, GoalPaceState.Unknown, null, null, null, null, reason);

    // As with the linked gold goal, dates beyond ten years are not useful estimates.
    internal static DateTimeOffset? Project(DateTimeOffset now, double remaining, double? perDay) =>
        perDay is > 0 && remaining / perDay is { } days && days <= Math.Min(3650, (DateTimeOffset.MaxValue - now).TotalDays)
            ? now.AddDays(days)
            : null;
}
