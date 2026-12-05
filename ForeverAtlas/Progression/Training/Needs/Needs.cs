using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Progression.Training.Needs;

/// <summary>
/// Trainer and riding entries of the catalog that apply to one character, with what stands between the character and each.
/// Which spells and skills are already trained is not observed by the addon, so every entry says so instead of guessing.
/// </summary>
[ReadModel]
public record TrainingNeeds(
    CharacterId CharacterId,
    CharacterName Name,
    bool IsDemo,
    int? Level,
    string? Class,
    long? ObservedCopper,
    DateTimeOffset? CopperObservedAt,
    SectionCompleteness ProfessionsCompleteness,
    IEnumerable<TrainingNeed> Needs,
    long AvailableKnownCostCopper,
    int AvailableWithUnknownCost,
    IEnumerable<string> Blocking,
    IEnumerable<string> NotModeled,
    CatalogVersion Catalog)
{
    static readonly string[] _notModeled =
    [
        "Which spells, ranks and skills are already trained (not observed by the addon)",
        "Trainer location and travel time",
        "Reputation discounts on trainer and riding prices",
        "Whether a rank is worth training for the way you play"
    ];

    public static async Task<TrainingNeeds?> TrainingNeedsForCharacter(CharacterId characterId, IReadModels rm)
    {
        var facts = await CharacterFacts.Load(characterId, rm);
        return facts is null ? null : Build(facts);
    }

    public static TrainingNeeds Build(CharacterFacts facts)
    {
        var character = facts.Character;
        var professions = character.Professions?.Completeness ?? SectionCompleteness.Unknown;
        var needs = FixtureCatalog.Training
            .Where(entry => entry.Class is null || character.Class is null || string.Equals(entry.Class, character.Class, StringComparison.OrdinalIgnoreCase))
            .Where(entry => entry.Profession is null || professions != SectionCompleteness.Complete || SkillIn(facts, entry.Profession) is not null)
            .Select(entry => NeedFor(entry, facts, professions))
            .OrderBy(need => need.State == TrainingNeedState.Available ? 0 : need.State == TrainingNeedState.Unknown ? 1 : 2)
            .ThenBy(need => need.RequiredLevel)
            .ThenBy(need => need.Key, StringComparer.Ordinal)
            .ToArray();

        var blocking = new List<string>();
        if (character.Level is null)
        {
            blocking.Add("The character's level was not observed, so availability is unknown.");
        }

        if (character.Class is null)
        {
            blocking.Add("The character's class was not observed, so class training for every class is listed.");
        }

        if (facts.ObservedCopper is null)
        {
            blocking.Add("Money was not observed, so affordability is unknown.");
        }

        if (professions != SectionCompleteness.Complete && FixtureCatalog.Training.Any(entry => entry.Profession is not null))
        {
            blocking.Add("Professions were not fully observed, so profession training may not apply to this character.");
        }

        var available = needs.Where(need => need.State == TrainingNeedState.Available).ToArray();
        return new(
            character.Id,
            character.Name,
            character.IsDemo,
            character.Level,
            character.Class,
            facts.ObservedCopper,
            character.Currency?.ObservedAt,
            professions,
            needs,
            available.Sum(need => need.CostCopper ?? 0L),
            available.Count(need => need.CostCopper is null),
            blocking,
            _notModeled,
            FixtureCatalog.Version);
    }

    static TrainingNeed NeedFor(TrainingEntry entry, CharacterFacts facts, SectionCompleteness professions)
    {
        var level = facts.Character.Level;
        var skill = entry.Profession is null ? null : SkillIn(facts, entry.Profession);
        var (state, reason) = (entry, level, skill) switch
        {
            (_, null, _) => (TrainingNeedState.Unknown, "Character level was not observed."),
            ({ Class: not null }, _, _) when facts.Character.Class is null => (TrainingNeedState.Unknown, "Character class was not observed."),
            (_, { } observed, _) when observed < entry.RequiredLevel =>
                (TrainingNeedState.LevelTooLow, $"Needs level {entry.RequiredLevel}; observed level is {observed}."),
            ({ Profession: not null }, _, null) when professions != SectionCompleteness.Complete =>
                (TrainingNeedState.Unknown, "Professions were not fully observed for this character."),
            ({ RequiredSkill: { } required }, _, { } current) when current < required =>
                (TrainingNeedState.SkillTooLow, $"Needs {entry.Profession} {required}; observed skill is {current}."),
            _ => (TrainingNeedState.Available, "Level and skill requirements are met. Whether it is already trained was not observed.")
        };
        var cost = entry.Cost?.Value;
        return new(
            entry.Key,
            entry.Kind,
            entry.Name,
            entry.RequiredLevel,
            level is { } now && now < entry.RequiredLevel ? entry.RequiredLevel - now : null,
            entry.Benefit,
            cost,
            cost is { } price && facts.ObservedCopper is { } copper ? copper >= price : null,
            cost is { } due && facts.ObservedCopper is { } held && held < due ? due - held : null,
            state,
            reason,
            entry.Provenance);
    }

    static int? SkillIn(CharacterFacts facts, string profession) =>
        facts.Character.Professions?.Skills.FirstOrDefault(skill => string.Equals(skill.ProfessionKey, profession, StringComparison.OrdinalIgnoreCase))?.Skill;
}

/// <summary>
/// One training entry for a character. A null cost is unknown; <see cref="Affordable"/> is null when cost or money is unknown.
/// </summary>
public record TrainingNeed(
    string Key,
    TrainingKind Kind,
    string Name,
    int RequiredLevel,
    int? LevelsAway,
    string Benefit,
    long? CostCopper,
    bool? Affordable,
    long? ShortfallCopper,
    TrainingNeedState State,
    string Reason,
    CatalogProvenance Provenance);
