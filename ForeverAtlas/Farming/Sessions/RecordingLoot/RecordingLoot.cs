using Cratis.Monads;
using ForeverAtlas.Farming.Sessions.Journal;

namespace ForeverAtlas.Farming.Sessions.RecordingLoot;

[Command]
public record RecordFarmLoot(FarmSessionId SessionId, int ItemId, string ItemName, int Quantity)
{
    public Result<FarmLootRecorded, ValidationResult> Handle(FarmSession? session) =>
        session is null
            ? ValidationResult.Error("The farm session does not exist.", [nameof(SessionId)])
            : session.Loot.Count() >= SessionLimits.MaxLinesPerSession && session.Loot.All(line => line.ItemId != ItemId)
                ? ValidationResult.Error("The session holds too many different items.", [nameof(ItemId)])
                : new FarmLootRecorded(ItemId, ItemName, Quantity);
}

public class RecordFarmLootValidator : CommandValidator<RecordFarmLoot>
{
    public RecordFarmLootValidator()
    {
        RuleFor(command => command.ItemId).GreaterThan(0);
        RuleFor(command => command.ItemName).NotEmpty().MaximumLength(SessionLimits.MaxItemNameLength);
        RuleFor(command => command.Quantity).InclusiveBetween(1, SessionLimits.MaxQuantityPerEntry);
    }
}

/// <summary>
/// Loot gained during a session. Carries quantities only; value is decided when the session is valued.
/// </summary>
[EventType("farm-loot-recorded")]
public record FarmLootRecorded(int ItemId, string ItemName, int Quantity)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? SourceKind { get; init; }
}
