namespace ForeverAtlas.Agenda.Timers;

public enum TimerStatus
{
    /// <summary>No ready time is known. Never shown as ready.</summary>
    Unknown = 0,

    /// <summary>The known ready time lies ahead.</summary>
    NotReady = 1,

    /// <summary>Seen ready when it was last recorded.</summary>
    Ready = 2,

    /// <summary>The ready time passed after the last record; nothing confirmed it in game.</summary>
    InferredReady = 3,

    /// <summary>Nothing was recorded for so long that the timer may have been used again.</summary>
    Stale = 4
}
