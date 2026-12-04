using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Professions.Matrix;

/// <summary>
/// The profession skill in effect for one character: the imported observation or the manual entry, whichever is newer.
/// </summary>
public record EffectiveProfession(
    CharacterId CharacterId,
    string CharacterName,
    string? Faction,
    string ProfessionKey,
    int Skill,
    int? MaxSkill,
    IReadOnlySet<int> KnownRecipeIds,
    string Source,
    DateTimeOffset? RecordedAt,
    string Knowledge)
{
    public bool Knows(int recipeId) => KnownRecipeIds.Contains(recipeId);
}

public record EffectiveCooldown(CharacterId CharacterId, string CooldownGroup, DateTimeOffset ReadyAt, DateTimeOffset RecordedAt);

/// <summary>
/// Professions and cooldowns of a workspace, combining imported observations with manual records.
/// </summary>
public record ProfessionState(IReadOnlyList<EffectiveProfession> Professions, IReadOnlyList<EffectiveCooldown> Cooldowns)
{
    public const string Imported = "import";
    public const string Manual = "manual";

    public const string CooldownReady = "ready";
    public const string CooldownWaiting = "waiting";
    public const string CooldownUnknown = "unknown";
    public const string CooldownNone = "none";

    public static async Task<ProfessionState> Load(WorkspaceId workspaceId, AccountSnapshot snapshot, IReadModels readModels)
    {
        var records = await readModels.Current<CharacterProfessionRecords>(candidate => candidate.WorkspaceId == workspaceId);
        return From(snapshot.Characters, records, snapshot.Now);
    }

    public static ProfessionState From(
        IEnumerable<CharacterDetail> characters,
        IEnumerable<CharacterProfessionRecords> records,
        DateTimeOffset now)
    {
        var byCharacter = records.ToDictionary(record => record.Id);
        var professions = new List<EffectiveProfession>();
        var cooldowns = new List<EffectiveCooldown>();
        foreach (var character in characters)
        {
            var manual = byCharacter.GetValueOrDefault(character.Id);
            professions.AddRange(ProfessionsOf(character, manual, now));
            cooldowns.AddRange((manual?.Cooldowns ?? []).Select(cooldown =>
                new EffectiveCooldown(character.Id, cooldown.CooldownGroup, cooldown.ReadyAt, cooldown.RecordedAt)));
        }

        return new(professions, cooldowns);
    }

    public EffectiveCooldown? CooldownOf(CharacterId characterId, string cooldownGroup) =>
        Cooldowns.FirstOrDefault(cooldown => cooldown.CharacterId == characterId && cooldown.CooldownGroup == cooldownGroup);

    /// <summary>
    /// Readiness of a cooldown group for a character. A cooldown nobody recorded is unknown, never assumed ready.
    /// </summary>
    public string CooldownStatus(CharacterId characterId, string? cooldownGroup, DateTimeOffset now) =>
        cooldownGroup is null ? CooldownNone :
        CooldownOf(characterId, cooldownGroup) is not { } cooldown ? CooldownUnknown :
        cooldown.ReadyAt <= now ? CooldownReady : CooldownWaiting;

    static IEnumerable<EffectiveProfession> ProfessionsOf(CharacterDetail character, CharacterProfessionRecords? manual, DateTimeOffset now)
    {
        var section = character.Professions;
        var imported = section is null || section.Completeness == SectionCompleteness.Unknown
            ? new Dictionary<string, ObservedProfession>()
            : section.Skills.GroupBy(skill => ProfessionKeys.Normalize(skill.ProfessionKey)).ToDictionary(group => group.Key, group => group.First());
        var entered = (manual?.Professions ?? []).ToDictionary(profession => profession.ProfessionKey);
        foreach (var key in imported.Keys.Union(entered.Keys).Order(StringComparer.Ordinal))
        {
            var markedKnown = (manual?.Recipes ?? []).Where(recipe => recipe.ProfessionKey == key).Select(recipe => recipe.RecipeId);
            var hasImport = imported.TryGetValue(key, out var skill);
            var hasManual = entered.TryGetValue(key, out var entry);
            var importedRecipes = hasImport ? skill!.KnownRecipeIds ?? [] : [];
            if (hasManual && (!hasImport || Nullable.Compare<DateTimeOffset>(entry!.RecordedAt, section!.ObservedAt) > 0))
            {
                yield return new(
                    character.Id, character.Name.Value, character.Faction, key, entry!.Skill, entry.MaxSkill,
                    importedRecipes.Concat(markedKnown).ToHashSet(), Manual, entry.RecordedAt,
                    Knowledge.Of(SectionCompleteness.Complete, entry.RecordedAt, now));
            }
            else
            {
                yield return new(
                    character.Id, character.Name.Value, character.Faction, key, skill!.Skill, skill.MaxSkill,
                    importedRecipes.Concat(markedKnown).ToHashSet(), Imported, section!.ObservedAt,
                    Knowledge.Of(section.Completeness, section.ObservedAt, now));
            }
        }
    }
}
