namespace ForeverAtlas.Workspaces.Changes;

/// <summary>What the player changed. Only player-authored statements appear here; imported observations never do.</summary>
public enum RecentChangeKind
{
    GoalDefined = 1,
    GoalRenamed = 2,
    GoalEdited = 3,
    GoalLinked = 4,
    GoalMarkedDone = 5,

    /// <summary>The done mark was cleared. Not undoable: the time of the earlier mark cannot be restored.</summary>
    GoalMarkCleared = 6,
    GoalArchived = 7,
    GoalRestored = 8,
    WantedItemAdded = 9,
    WantedItemChanged = 10,
    WantedItemRemoved = 11
}
