// Frozen legacy oracle (D5, D25): what the legacy undo decided for a gold goal or collection target. No new members.
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Workspaces.Changes.Listing;

namespace ForeverAtlas.Workspaces.Changes.Undoing;

internal static class WorkspaceGoalUndo
{
    internal static async Task<(object? Compensation, UndoProblem? Problem)> Decide(
        WorkspaceId workspace, RecentChange change, GoalTree? tree, GoldGoalBook? gold, CollectionGoalBook? collections,
        Func<Guid, Task<CharacterDetail?>> character)
    {
        if (change.Gold is { } goal)
        {
            if (gold is not { IsDeleted: false } || gold.Find(goal.Id) != goal.After) return (null, UndoProblem.StateChanged);
            if (goal.Before is null && tree?.Goals.Any(row => row.Target.GoldGoalId == goal.Id.Value) == true)
                return (null, new("Another goal measures this gold goal. Remove its reference first."));
            if (goal.Before is not null && goal.After is null && gold.Goals.Length >= GoldGoalBook.MaximumGoals)
                return (null, new("Close a gold goal before restoring this one."));
            if (goal.Before?.CharacterId is CharacterId owner &&
                (await character(owner.Value) is not { RetiredAt: null } member || member.WorkspaceId != workspace))
                return (null, new("The earlier character is not active in this workspace."));
            return (new GoldGoalRestored(goal.Id, goal.Before), null);
        }

        if (change.Collection is not { } target || collections is not { IsDeleted: false } ||
            collections.Find(target.Kind, target.Id) != target.After) return (null, UndoProblem.StateChanged);
        if (target.Before is null && tree?.Goals.Any(row => row.Target.CollectionKind == target.Kind && row.Target.CollectibleId == target.Id.Value) == true)
            return (null, new("Another goal measures this collection goal. Remove its reference first."));
        if (target.Before is not null && target.After is null && collections.Targets.Length >= 200)
            return (null, new("Close a collection goal before restoring this one."));
        return (new CollectionGoalRestored(target.Kind, target.Id, target.Before), null);
    }
}
