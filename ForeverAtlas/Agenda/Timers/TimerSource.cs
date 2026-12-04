namespace ForeverAtlas.Agenda.Timers;

/// <summary>
/// Where a timer's ready time came from. A manual entry is the player's claim; an observation comes from
/// an import. Only manual entry exists today.
/// </summary>
public enum TimerSource
{
    Manual = 0,
    Observed = 1
}
