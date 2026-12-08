using Cratis.Monads;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.Ending;

[Command]
public record EndFarmSession(FarmSessionId SessionId)
{
    public Result<FarmSessionEnded, ValidationResult> Handle(FarmSession? session) =>
        session is null or { State: FarmSessionState.Ended }
            ? ValidationResult.Error("Only a running or paused session can be ended.", [nameof(SessionId)])
            : new FarmSessionEnded(LootValuation.AgainstReferenceTable(session.Loot.Select(line => line.ItemId)));
}

/// <summary>
/// A session ended and its loot was valued at that moment. The valuation is an estimate, not proceeds.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-ended")]
public record FarmSessionEnded(LootValuation Valuation);

/// <summary>
/// A reported session ended without a loot valuation.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-ended-without-valuation")]
public record FarmSessionEndedWithoutValuation
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public FarmLootCapture? LootCapture { get; init; }
}
