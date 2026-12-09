// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.GoalClosing;
using ForeverAtlas.Progression.Gear.GoalSetting;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Progression.Reputation.GoalClosing;
using ForeverAtlas.Progression.Reputation.GoalSetting;
using ForeverAtlas.Progression.Reputation.Progress;

namespace ForeverAtlas.Workspaces.Changes.Journal;

public record ReputationGoalChange(FactionKey Faction, ReputationGoal? Before, ReputationGoal? After);

public record GearGoalChange(int Slot, GearGoal[] Before, GearGoal[] After);

internal partial record StreamChanges
{
    internal static StreamChanges? Reduce(ReputationGoalSet set, StreamChanges? current, EventContext context) =>
        ReputationChanged(current, context, set.Faction, ReputationState.Reduce(set, current?.Reputation, context));

    internal static StreamChanges? Reduce(ReputationGoalClosed closed, StreamChanges? current, EventContext context) =>
        ReputationChanged(current, context, closed.Faction, ReputationState.Reduce(closed, current?.Reputation, context));

    internal static StreamChanges? Reduce(ReputationGoalRestored restored, StreamChanges? current, EventContext context) =>
        ReputationChanged(current, context, restored.Faction, ReputationState.Reduce(restored, current?.Reputation, context));

    internal static StreamChanges? Reduce(GearUpgradeGoalSet set, StreamChanges? current, EventContext context) =>
        GearChanged(current, context, set.Slot, CharacterGearPlan.Reduce(set, current?.Gear, context));

    internal static StreamChanges? Reduce(GearUpgradeGoalClosed closed, StreamChanges? current, EventContext context) =>
        GearChanged(current, context, closed.Slot, CharacterGearPlan.Reduce(closed, current?.Gear, context));

    internal static StreamChanges? Reduce(GearGoalSlotRestored restored, StreamChanges? current, EventContext context) =>
        GearChanged(current, context, restored.Slot, CharacterGearPlan.Reduce(restored, current?.Gear, context));

    static StreamChanges? ReputationChanged(StreamChanges? current, EventContext context, FactionKey faction, ReputationState reputation)
    {
        var before = ReputationGoalFor(current?.Reputation, faction);
        var after = ReputationGoalFor(reputation, faction);
        if (before == after) return current;
        var state = Start(current, context, null) with { Reputation = reputation };
        return state.Record(context, RecentChangeKind.ReputationGoalChanged, $"reputation:{faction.Value}", state.State,
            FixtureCatalog.Factions.FirstOrDefault(row => row.Key == faction)?.Name, state.Character(), null,
            reputation: new(faction, before, after));
    }

    static StreamChanges? GearChanged(StreamChanges? current, EventContext context, int slot, CharacterGearPlan gear)
    {
        var before = GearGoalsFor(current?.Gear, slot).ToArray();
        var after = GearGoalsFor(gear, slot).ToArray();
        if (before.SequenceEqual(after)) return current;
        var state = Start(current, context, null) with { Gear = gear };
        return state.Record(context, RecentChangeKind.GearGoalChanged, $"gear:{slot}", state.State, null, state.Character(),
            after.LastOrDefault()?.Item.Value ?? before.LastOrDefault()?.Item.Value, gear: new(slot, before, after));
    }

    internal static ReputationGoal? ReputationGoalFor(ReputationState? state, FactionKey faction) =>
        state?.Goals.FirstOrDefault(goal => goal.Faction == faction);

    internal static IEnumerable<GearGoal> GearGoalsFor(CharacterGearPlan? state, int slot) =>
        state?.Goals.Where(goal => goal.Slot == slot) ?? [];
}
