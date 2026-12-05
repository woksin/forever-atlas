using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Matrix.Records;

namespace ForeverAtlas.Professions.Cooldowns.Record;

/// <summary>
/// Records when a profession cooldown group of a character is ready again, as the user read it in game.
/// </summary>
[Command]
public record RecordProfessionCooldown(CharacterId CharacterId, string CooldownGroup, DateTimeOffset ReadyAt)
{
    public Result<ProfessionCooldownRecorded, ValidationResult> Handle(CharacterProfessionRecords? records) =>
        records is null
            ? ValidationResult.Error("The character has not been observed in this workspace.", [nameof(CharacterId)])
            : new ProfessionCooldownRecorded(ProfessionKeys.Normalize(CooldownGroup), ReadyAt);
}

public class RecordProfessionCooldownValidator : CommandValidator<RecordProfessionCooldown>
{
    public RecordProfessionCooldownValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.CooldownGroup).NotEmpty().MaximumLength(40);
        RuleFor(command => command.ReadyAt).NotEqual(default(DateTimeOffset));
    }
}

[EventType("profession-cooldown-recorded")]
public record ProfessionCooldownRecorded(string CooldownGroup, DateTimeOffset ReadyAt);

[EventType("addon-recipe-cooldown-observed")]
public record AddonRecipeCooldownObserved(
    ImportBatchId ImportBatchId, string ProfessionKey, string CooldownGroup, string? RecipeName,
    DateTimeOffset ReadyAt, DateTimeOffset ObservedAt);
