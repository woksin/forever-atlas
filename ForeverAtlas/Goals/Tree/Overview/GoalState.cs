namespace ForeverAtlas.Goals.Tree.Overview;

/// <summary>
/// Where a goal stands. <see cref="Reached"/> is what observations show; <see cref="MarkedDone"/> is the player's
/// own mark. <see cref="Unknown"/> means the observations needed to tell are missing; it is never read as open or zero.
/// </summary>
public enum GoalState
{
    Unknown = 0,
    Open = 1,
    Reached = 2,
    MarkedDone = 3
}
