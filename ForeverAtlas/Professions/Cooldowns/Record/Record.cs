using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Professions.Cooldowns.Record;

/// <summary>
/// Records when a profession cooldown group of a character is ready again, as the user read it in game.
/// </summary>
[Command]
public record RecordProfessionCooldown(CharacterId CharacterId, CooldownGroupKey CooldownGroup, DateTimeOffset ReadyAt)
{
    public Result<ProfessionCooldownRecorded, ValidationResult> Handle(CharacterProfessionRecords? records) =>
        records is null
            ? ValidationResult.Error("The character has not been observed in this workspace.", [nameof(CharacterId)])
            : new ProfessionCooldownRecorded(ProfessionKeys.Normalize(CooldownGroup?.Value), ReadyAt);
}

public class RecordProfessionCooldownValidator : CommandValidator<RecordProfessionCooldown>
{
    public RecordProfessionCooldownValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.CooldownGroup == null ? null : command.CooldownGroup.Value)
            .NotEmpty().MaximumLength(40)
            .OverridePropertyName(nameof(RecordProfessionCooldown.CooldownGroup));
        RuleFor(command => command.ReadyAt).NotEqual(default(DateTimeOffset));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("profession-cooldown-recorded")]
public record ProfessionCooldownRecorded(string CooldownGroup, DateTimeOffset ReadyAt);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("addon-recipe-cooldown-observed")]
public record AddonRecipeCooldownObserved(
    ImportBatchId ImportBatchId, string ProfessionKey, string CooldownGroup, string? RecipeName,
    DateTimeOffset ReadyAt, DateTimeOffset ObservedAt);
