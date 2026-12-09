namespace ForeverAtlas.Goals.Tree;

/// <summary>
/// What a goal is measured against. No measure carries game data of its own.
/// </summary>
public enum GoalMeasure
{
    /// <summary>No observation exists for it; only the player can say it is done.</summary>
    Manual = 0,

    /// <summary>An existing gold goal of the workspace (observed coin against its target).</summary>
    Gold = 1,

    /// <summary>The last observed level of every owner.</summary>
    Level = 2,

    /// <summary>The last observed standing of every owner with one faction.</summary>
    Reputation = 3,

    /// <summary>The profession skill in effect for every owner (import or manual entry, whichever is newer).</summary>
    ProfessionSkill = 4,

    /// <summary>The quantity of one item held in available stock by the owners, or by the workspace.</summary>
    ItemsHeld = 5,

    /// <summary>An existing collection target of the workspace and its acquired mark.</summary>
    Collection = 6,

    /// <summary>At least one sub-goal exists and all direct sub-goals are done.</summary>
    SubGoals = 7
}
