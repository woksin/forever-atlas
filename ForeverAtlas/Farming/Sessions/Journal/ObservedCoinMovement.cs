namespace ForeverAtlas.Farming.Sessions.Journal;

public enum CoinWindowKind
{
    Other,
    Vendor,
    Mailbox,
    Trade,
    AuctionHouse,
    QuestTurnIn
}

public record CoinWindowTotal(CoinWindowKind Kind, long InCopper, long OutCopper);

/// <summary>Purse movement while a session was active, not proof of cash origin or profit.</summary>
public record ObservedCoinMovement(bool Partial, CoinWindowTotal[] Rows)
{
    internal decimal NetCopper => Rows.Sum(row => (decimal)row.InCopper - row.OutCopper);
}

[EventType("farm-session-coin-movement-observed")]
public record FarmSessionCoinMovementObserved(ObservedCoinMovement Movement);
