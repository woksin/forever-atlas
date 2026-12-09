using Cratis.Monads;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.RecordingLoot;

[Command]
public record RecordFarmLoot(FarmSessionId SessionId, ItemKey? ItemId, FarmLootItemName ItemName, FarmLootQuantity Quantity)
{
    public Result<FarmLootRecorded, ValidationResult> Handle(FarmSession? session)
    {
        var itemId = ItemId?.Value ?? 0;
        return session is null
            ? ValidationResult.Error("The farm session does not exist.", [nameof(SessionId)])
            : session.Loot.Count() >= SessionLimits.MaxLinesPerSession && session.Loot.All(line => line.ItemId != itemId)
                ? ValidationResult.Error("The session holds too many different items.", [nameof(ItemId)])
                : new FarmLootRecorded(itemId, ItemName.Value, Quantity.Value);
    }
}

public class RecordFarmLootValidator : CommandValidator<RecordFarmLoot>
{
    public RecordFarmLootValidator()
    {
        RuleFor(command => (command.ItemId == null ? (int?)null : command.ItemId.Value) ?? 0)
            .GreaterThan(0)
            .OverridePropertyName(nameof(RecordFarmLoot.ItemId));
        RuleFor(command => command.ItemName == null ? null : command.ItemName.Value)
            .NotEmpty().MaximumLength(SessionLimits.MaxItemNameLength)
            .OverridePropertyName(nameof(RecordFarmLoot.ItemName));
        RuleFor(command => command.Quantity == null ? 0 : command.Quantity.Value)
            .InclusiveBetween(1, SessionLimits.MaxQuantityPerEntry)
            .OverridePropertyName(nameof(RecordFarmLoot.Quantity));
    }
}

/// <summary>
/// Loot gained during a session. Carries quantities only; value is decided when the session is valued.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-loot-recorded")]
public record FarmLootRecorded(int ItemId, string ItemName, int Quantity)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? SourceKind { get; init; }
}
