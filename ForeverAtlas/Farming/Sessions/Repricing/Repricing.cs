using Cratis.Monads;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.Repricing;

[Command]
public record RepriceFarmSessionLoot(FarmSessionId SessionId)
{
    public Result<FarmSessionLootRepriced, ValidationResult> Handle(FarmSession? session) =>
        session switch
        {
            { State: FarmSessionState.Ended, Source: FarmSessionSource.AddonTelemetry } =>
                ValidationResult.Error("The sample price table cannot value addon bag gains.", [nameof(SessionId)]),
            { State: FarmSessionState.Ended, Source: FarmSessionSource.LootAppraiserReloaded } =>
                ValidationResult.Error("The sample price table cannot value imported LootAppraiser sessions.", [nameof(SessionId)]),
            { State: FarmSessionState.Ended } =>
                new FarmSessionLootRepriced(LootValuation.AgainstReferenceTable(session.Loot.Select(line => line.ItemId))),
            _ => ValidationResult.Error("Only an ended session can be repriced.", [nameof(SessionId)])
        };
}

/// <summary>
/// The session's loot was valued again against the then-current reference. The valuation made when the
/// session ended is kept beside it.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-loot-repriced")]
public record FarmSessionLootRepriced(LootValuation Valuation);
