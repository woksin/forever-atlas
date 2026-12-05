namespace ForeverAtlas.Market.Watchlist;

public enum AlertState
{
    Triggered = 0,
    Snoozed = 1,
    Dismissed = 2,
    NoObservation = 3,
    FutureObservation = 4,
    OldObservation = 5,
    NoAsk = 6,
    WithinThresholds = 7
}
