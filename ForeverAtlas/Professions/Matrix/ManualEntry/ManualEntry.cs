using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Professions.Matrix.ManualEntry;

/// <summary>
/// Records a profession skill the user typed in, for characters whose professions were not imported.
/// The record is kept apart from observations and shown as a manual entry.
/// </summary>
[Command]
public record RecordProfessionManually(CharacterId CharacterId, ProfessionKey ProfessionKey, ProfessionSkill Skill, ProfessionSkill? MaxSkill)
{
    public Result<ProfessionManuallyRecorded, ValidationResult> Handle(CharacterProfessionRecords? records) =>
        records is null
            ? ValidationResult.Error("The character has not been observed in this workspace.", [nameof(CharacterId)])
            : new ProfessionManuallyRecorded(ProfessionKeys.Normalize(ProfessionKey?.Value), Skill?.Value ?? 0, MaxSkill?.Value);
}

public class RecordProfessionManuallyValidator : CommandValidator<RecordProfessionManually>
{
    public RecordProfessionManuallyValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.ProfessionKey == null ? null : command.ProfessionKey.Value)
            .NotEmpty().MaximumLength(40)
            .OverridePropertyName(nameof(RecordProfessionManually.ProfessionKey));
        RuleFor(command => command.Skill == null ? 0 : command.Skill.Value)
            .InclusiveBetween(0, 10_000)
            .OverridePropertyName(nameof(RecordProfessionManually.Skill));
        RuleFor<ProfessionSkill?>(command => command.MaxSkill)
            .Must((command, maxSkill) => maxSkill is null || maxSkill.Value >= (command.Skill?.Value ?? 0))
            .WithMessage("The maximum skill cannot be lower than the skill.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("profession-manually-recorded")]
public record ProfessionManuallyRecorded(string ProfessionKey, int Skill, int? MaxSkill);
