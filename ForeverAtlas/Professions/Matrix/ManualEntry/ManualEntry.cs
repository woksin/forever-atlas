using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Matrix.Records;

namespace ForeverAtlas.Professions.Matrix.ManualEntry;

/// <summary>
/// Records a profession skill the user typed in, for characters whose professions were not imported.
/// The record is kept apart from observations and shown as a manual entry.
/// </summary>
[Command]
public record RecordProfessionManually(CharacterId CharacterId, string ProfessionKey, int Skill, int? MaxSkill)
{
    public Result<ProfessionManuallyRecorded, ValidationResult> Handle(CharacterProfessionRecords? records) =>
        records is null
            ? ValidationResult.Error("The character has not been observed in this workspace.", [nameof(CharacterId)])
            : new ProfessionManuallyRecorded(ProfessionKeys.Normalize(ProfessionKey), Skill, MaxSkill);
}

public class RecordProfessionManuallyValidator : CommandValidator<RecordProfessionManually>
{
    public RecordProfessionManuallyValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.ProfessionKey).NotEmpty().MaximumLength(40);
        RuleFor(command => command.Skill).InclusiveBetween(0, 10_000);
        RuleFor(command => command.MaxSkill)
            .Must((command, maxSkill) => maxSkill is null || maxSkill >= command.Skill)
            .WithMessage("The maximum skill cannot be lower than the skill.");
    }
}

[EventType("profession-manually-recorded")]
public record ProfessionManuallyRecorded(string ProfessionKey, int Skill, int? MaxSkill);
