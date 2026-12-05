namespace ForeverAtlas.Goals.Gold;

/// <summary>
/// Where a gold goal stands at the moment of reading.
/// </summary>
public enum GoldGoalStatus
{
    /// <summary>No gold has been observed for the goal's scope, so nothing can be said.</summary>
    Unknown = 0,

    /// <summary>Observed gold is at or above the target.</summary>
    Reached = 1,

    /// <summary>The deadline has passed and the target was not reached.</summary>
    Overdue = 2,

    /// <summary>No recorded cash flow in the pace window, or the recorded net is not positive; no date can be projected.</summary>
    NoPace = 3,

    /// <summary>At the recorded pace the target is reached on or before the deadline.</summary>
    OnTrack = 4,

    /// <summary>At the recorded pace the target is reached after the deadline.</summary>
    Behind = 5,

    /// <summary>No deadline; a date is projected from the recorded pace.</summary>
    Projected = 6
}
