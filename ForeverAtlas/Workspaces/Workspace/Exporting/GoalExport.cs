using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Progression.Reputation.Progress;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>
/// An open gold goal as the player set it (ADR 0136). Closed goals are not in the read model, so they are not exported.
/// </summary>
public record GoldGoalExport(
    Guid Id, string Name, long TargetCopper, Guid? CharacterId, DateTimeOffset? Deadline, int PaceWindowDays, int? DailyMinutes, DateTimeOffset SetAt)
{
    internal static GoldGoalExport From(GoldGoal goal) => new(
        goal.Id.Value, goal.Name, goal.TargetCopper, goal.CharacterId?.Value, goal.Deadline, goal.PaceWindowDays, goal.DailyMinutes, goal.SetAt);
}

/// <summary>An open collection target with its manual acquired mark, if the player made one.</summary>
public record CollectionGoalExport(
    CollectionKind Kind, int CollectibleId, int BlockMinutes, int? SharedRun, DateTimeOffset? ManuallyAcquiredAt)
{
    internal static CollectionGoalExport From(CollectionTarget target) =>
        new(target.Kind, target.CollectibleId.Value, target.BlockMinutes, target.SharedRun, target.ManuallyAcquiredAt);
}

/// <summary>One character's open reputation goal.</summary>
public record ReputationGoalExport(Guid CharacterId, int Faction, ReputationStanding Target, DateTimeOffset SetAt)
{
    internal static ReputationGoalExport From(Guid characterId, ReputationGoal goal) => new(characterId, goal.Faction.Value, goal.Target, goal.SetAt);
}

/// <summary>One character's open gear upgrade goal. Closed and superseded goals are history and are not exported.</summary>
public record GearUpgradeGoalExport(Guid CharacterId, int Slot, int ItemId, string? PathKey, DateTimeOffset SetAt)
{
    internal static GearUpgradeGoalExport From(Guid characterId, GearGoal goal) => new(characterId, goal.Slot, goal.Item.Value, goal.PathKey, goal.SetAt);
}

/// <summary>
/// A goal of the account goal tree as it stands now. Archived goals are no longer in the tree and are not exported.
/// </summary>
public record AccountGoalExport(
    Guid Id, string Name, GoalTarget Target, Guid[] Owners, DateTimeOffset? Deadline, Guid? ParentId, Guid[] DependsOn,
    DateTimeOffset DefinedAt, DateTimeOffset? MarkedDoneAt)
{
    internal static AccountGoalExport From(AccountGoal goal) => new(
        goal.Id.Value, goal.Name, goal.Target, [.. goal.Owners.Select(owner => owner.Value)], goal.Deadline, goal.ParentId?.Value,
        [.. goal.DependsOn.Select(id => id.Value)], goal.DefinedAt, goal.MarkedDoneAt);
}
