using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.Journal;

public enum CoinWindowKind
{
    Other,
    Vendor,
    Mailbox,
    Trade,
    AuctionHouse,
    QuestTurnIn,
    Loot
}

public record LootCoinTotal(string SourceKind, long InCopper);

public record CoinWindowTotal(CoinWindowKind Kind, long InCopper, long OutCopper)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public LootCoinTotal[]? LootSources { get; init; }
}

/// <summary>Purse movement while a session was active, not proof of cash origin or profit.</summary>
public record ObservedCoinMovement(bool Partial, CoinWindowTotal[] Rows)
{
    internal decimal NetCopper => Rows.Sum(row => (decimal)row.InCopper - row.OutCopper);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-coin-movement-observed")]
public record FarmSessionCoinMovementObserved(ObservedCoinMovement Movement);
