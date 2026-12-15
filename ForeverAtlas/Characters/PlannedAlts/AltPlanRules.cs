using Cratis.Arc.Commands;
using FluentValidation;
using ForeverAtlas.Onboarding.Setup.Mapping;
using ForeverAtlas.Professions;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using CharacterRosterIntent = ForeverAtlas.Characters.RosterPlan.RosterPlan;

namespace ForeverAtlas.Characters.PlannedAlts;

public interface IDescribePlannedAlt
{
    IntendedClass Class { get; }
    IntendedRace Race { get; }
    CharacterFaction Faction { get; }
    IntendedRealm Realm { get; }
    PlannedAltPurpose Purpose { get; }
    ProfessionKey? FirstProfession { get; }
    ProfessionKey? SecondProfession { get; }
    AltNameIdea? NameIdea { get; }
    AltPlanNote? Note { get; }
}

internal static class AltPlanRules
{
    internal static bool Active(WorkspaceContents? workspace, WorkspaceId? id) =>
        id is { Value: var key } && key != Guid.Empty && workspace is { IsDeleted: false } && workspace.Id == id;

    internal static void RequireIntent<T>(this CommandValidator<T> validator) where T : IDescribePlannedAlt
    {
        validator.RuleFor<IntendedClass?>(c => c.Class).Must(value => RequiredText(value?.Value, 64)).WithMessage("Enter a class of up to 64 characters.");
        validator.RuleFor<IntendedRace?>(c => c.Race).Must(value => RequiredText(value?.Value, 64)).WithMessage("Enter a race of up to 64 characters.");
        validator.RuleFor<CharacterFaction?>(c => c.Faction).Must(ValidFaction).WithMessage("Choose Alliance or Horde.");
        validator.RuleFor<IntendedRealm?>(c => c.Realm).Must(value => RequiredText(value?.Value, 96)).WithMessage("Enter a realm of up to 96 characters.");
        validator.RuleFor(c => c.Purpose).IsInEnum();
        validator.RuleFor<ProfessionKey?>(c => c.FirstProfession).Must(ValidProfession).WithMessage("Enter a profession of up to 96 characters or leave it empty.");
        validator.RuleFor<ProfessionKey?>(c => c.SecondProfession).Must(ValidProfession).WithMessage("Enter a profession of up to 96 characters or leave it empty.")
            .Must((command, value) => DifferentProfessions(command.FirstProfession, value))
            .WithMessage("Choose two different professions.");
        validator.RuleFor<AltNameIdea?>(c => c.NameIdea).Must(value => OptionalText(value?.Value, 64)).WithMessage("Keep the name idea to 64 characters.");
        validator.RuleFor<AltPlanNote?>(c => c.Note).Must(ValidNote).WithMessage("Keep the note to 1000 characters.");
    }

    internal static PlannedAltIntent Intent(this IDescribePlannedAlt command) => new(
        new(command.Class.Value.Trim()), new(command.Race.Value.Trim()), command.Faction, new(command.Realm.Value.Trim()), command.Purpose,
        Profession(command.FirstProfession), Profession(command.SecondProfession),
        Optional(command.NameIdea?.Value) is { } name ? new(name) : null, Optional(command.Note?.Value) is { } note ? new(note) : null);

    internal static bool ValidIntent(PlannedAltIntent? intent) => intent is not null &&
        ValidCharacterIntent(intent) && Enum.IsDefined(intent.Purpose) && ValidProfessions(intent.FirstProfession, intent.SecondProfession) &&
        OptionalText(intent.NameIdea?.Value, 64) && ValidNote(intent.Note);

    static bool ValidCharacterIntent(PlannedAltIntent intent) => RequiredText(intent.Class?.Value, 64) && RequiredText(intent.Race?.Value, 64) &&
        ValidFaction(intent.Faction) && RequiredText(intent.Realm?.Value, 96);

    static bool ValidProfessions(ProfessionKey? first, ProfessionKey? second) =>
        ValidProfession(first) && ValidProfession(second) && DifferentProfessions(first, second);

    static bool ValidFaction(CharacterFaction? faction) => faction?.Value is "Alliance" or "Horde";
    static bool ValidNote(AltPlanNote? note) => note is null || note.Value is { Length: <= 1000 };
    static bool DifferentProfessions(ProfessionKey? first, ProfessionKey? second) =>
        Profession(second) is not { } key || key != Profession(first);

    static bool RequiredText(string? value, int limit) => !string.IsNullOrWhiteSpace(value) && OptionalText(value, limit);
    static bool OptionalText(string? value, int limit) => value is null || (value.Length <= limit && !value.Any(char.IsControl));
    static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    static bool ValidProfession(ProfessionKey? profession) => OptionalText(profession?.Value, CharacterRosterIntent.MaximumSkillLength) &&
        (Optional(profession?.Value) is null || Profession(profession) is not null);

    static ProfessionKey? Profession(ProfessionKey? profession) => Optional(profession?.Value) is { } value &&
        CharacterRosterIntent.SkillKey(value) is { Length: > 0 } key ? new(key) : null;
}
