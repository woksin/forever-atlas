using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Goals.Gold.Progress;

namespace ForeverAtlas.Goals.Gold.Committed;

internal static class CommitmentPositions
{
    internal static IEnumerable<GoldClaim> Floors(CharacterDetail[] roster, GoldGoal[] goals)
    {
        var scoped = goals.ToLookup(goal => goal.CharacterId);
        decimal sharedCharacterFloors = 0;
        foreach (var character in roster)
        {
            var reserve = character.GoldReserveCopper;
            if (reserve is { } amount)
                yield return new($"reserve:{character.Id.Value}", "reserve", null, character.Id, null, null,
                    GoldCopperRange.Exactly(amount), [new("reserveSet", character.GoldReserveSetAt)]);

            var covered = reserve.GetValueOrDefault();
            foreach (var goal in GoalFloors(scoped[character.Id], covered)) yield return goal;
            sharedCharacterFloors += Math.Max(covered, scoped[character.Id].Select(goal => goal.TargetCopper).DefaultIfEmpty().Max());
        }

        // Account goals can reuse protection on active characters, but never their shopping or fees.
        foreach (var goal in GoalFloors(scoped[null], sharedCharacterFloors)) yield return goal;
    }

    static IEnumerable<GoldClaim> GoalFloors(IEnumerable<GoldGoal> goals, decimal alreadyProtected)
    {
        decimal sameScope = 0;
        foreach (var goal in goals.OrderByDescending(goal => goal.TargetCopper).ThenBy(goal => goal.Id.Value))
        {
            var amount = goal.TargetCopper;
            yield return new GoldClaim($"goal:{goal.Id.Value}", "goal", goal.Name, goal.CharacterId, null, goal.Id,
                GoldCopperRange.Exactly(amount), [new("goalSet", goal.SetAt)])
            {
                Counted = new(Math.Max(0, amount - Math.Max(sameScope, alreadyProtected)), Math.Max(0, amount - sameScope))
            };
            sameScope = Math.Max(sameScope, amount);
        }
    }

    internal static GoldCommitmentPosition For(IReadOnlyCollection<CharacterDetail> roster, IEnumerable<GoldClaim> claims, DateTimeOffset now)
    {
        var balances = ObservedBalances(roster, now).ToArray();
        decimal? observed = balances.Length > 0 ? balances.Sum(balance => (decimal)balance.Copper) : null;
        var (counted, overlap, unpriced) = Count(claims);
        return new(observed, balances.Min(balance => (DateTimeOffset?)balance.At), roster.Count - balances.Length, counted, overlap,
            observed is { } held ? new(Math.Max(0, held - (counted.High ?? held)), Math.Max(0, held - counted.Low)) : null,
            observed is { } total ? new(Math.Max(0, counted.Low - total), counted.High is { } high ? Math.Max(0, high - total) : null) : null, unpriced);
    }

    static IEnumerable<(long Copper, DateTimeOffset At)> ObservedBalances(IEnumerable<CharacterDetail> roster, DateTimeOffset now)
    {
        foreach (var character in roster)
            if (character.Currency is { Completeness: SectionCompleteness.Complete, Copper.Value: >= 0 and var copper, ObservedAt: { } at } && at <= now)
                yield return (copper, at);
    }

    static (GoldCopperRange Counted, GoldCopperRange Overlap, int Unpriced) Count(IEnumerable<GoldClaim> claims)
    {
        decimal low = 0, overlapLow = 0, overlapHigh = 0;
        decimal? high = 0;
        var unpriced = 0;
        foreach (var claim in claims)
        {
            low += claim.Counted?.Low ?? 0;
            high += claim.Counted?.High;
            if (claim.Counted?.High is null) unpriced++;
            if (claim is not { Source: "goal", Amount: { } goal, Counted: { High: { } countedHigh } counted }) continue;
            overlapLow += goal.Low - countedHigh;
            overlapHigh += goal.Low - counted.Low;
        }
        return (new(low, high), new(overlapLow, overlapHigh), unpriced);
    }
}
