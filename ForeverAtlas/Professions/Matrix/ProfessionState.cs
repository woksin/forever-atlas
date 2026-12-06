using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Professions.Recipes.Observing;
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
    internal bool SkillKnown { get; init; } = true;

    public bool Knows(int recipeId) => KnownRecipeIds.Contains(recipeId);
}

public record EffectiveCooldown(CharacterId CharacterId, string CooldownGroup, DateTimeOffset ReadyAt, DateTimeOffset RecordedAt)
{
    internal string? Source { get; init; }
    internal bool DemonstratedCooldown { get; init; }
}

/// <summary>
/// Professions and cooldowns of a workspace, combining imported observations with manual records.
/// </summary>
public record ProfessionState(IReadOnlyList<EffectiveProfession> Professions, IReadOnlyList<EffectiveCooldown> Cooldowns)
{
    internal RecipeLookup Catalog { get; init; } = RecipeLookup.Fixtures;

    public const string Imported = "import";
    public const string Manual = "manual";

    public const string CooldownReady = "ready";
    public const string CooldownWaiting = "waiting";
    public const string CooldownUnknown = "unknown";
    public const string CooldownNone = "none";

    public static async Task<ProfessionState> Load(WorkspaceId workspaceId, AccountSnapshot snapshot, IReadModels readModels)
    {
        var records = await readModels.Current<CharacterProfessionRecords>(candidate => candidate.WorkspaceId == workspaceId);
        var recipes = await readModels.Current<KnownRecipeObservation>(recipe => recipe.WorkspaceId == workspaceId);
        return From(snapshot.Characters, records, snapshot.Now, recipes);
    }

    public static ProfessionState From(
        IEnumerable<CharacterDetail> characters,
        IEnumerable<CharacterProfessionRecords> records,
        DateTimeOffset now) => From(characters, records, now, []);

    internal static ProfessionState From(
        IEnumerable<CharacterDetail> characters,
        IEnumerable<CharacterProfessionRecords> records,
        DateTimeOffset now,
        IEnumerable<KnownRecipeObservation> recipes)
    {
        var known = recipes.ToLookup(recipe => recipe.CharacterId);
        var catalog = new List<KnownRecipeObservation>();
        var byCharacter = records.ToDictionary(record => record.Id);
        var professions = new List<EffectiveProfession>();
        var cooldowns = new List<EffectiveCooldown>();
        foreach (var character in characters)
        {
            var manual = byCharacter.GetValueOrDefault(character.Id);
            var observed = known[character.Id].ToArray();
            catalog.AddRange(observed);
            professions.AddRange(ProfessionsOf(character, manual, now, observed));
            cooldowns.AddRange((manual?.Cooldowns ?? []).Select(cooldown =>
                new EffectiveCooldown(character.Id, cooldown.CooldownGroup, cooldown.ReadyAt, cooldown.RecordedAt)
                {
                    Source = cooldown.Source,
                    DemonstratedCooldown = cooldown.DemonstratedCooldown
                }));
        }

        return new(professions, cooldowns)
        {
            Catalog = new(catalog, cooldowns.Where(cooldown => cooldown.DemonstratedCooldown).Select(cooldown => cooldown.CooldownGroup)
                .ToHashSet(StringComparer.Ordinal))
        };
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

    static int[] LegacyRecipeIds(ProfessionsSection? legacy, string key) => legacy is null || legacy.Completeness == SectionCompleteness.Unknown
        ? []
        : [.. legacy.Skills.Where(skill => ProfessionKeys.ForRecipeCatalog(skill.ProfessionKey) == key).SelectMany(skill => skill.KnownRecipeIds)];

    static IEnumerable<EffectiveProfession> ProfessionsOf(
        CharacterDetail character, CharacterProfessionRecords? manual, DateTimeOffset now, KnownRecipeObservation[] recipes)
    {
        var legacy = character.Professions;
        var section = character.ProfessionSkillLines is { } lines
            ? new ProfessionsSection(lines.Completeness, lines.ObservedAt, lines.Lines.Select(line =>
                new ObservedProfession(line.Key, line.Skill, line.MaxSkill, LegacyRecipeIds(legacy, line.Key))))
            : legacy;
        var imported = section is null || section.Completeness == SectionCompleteness.Unknown
            ? new Dictionary<string, ObservedProfession>()
            : section.Skills.GroupBy(skill => ProfessionKeys.ForRecipeCatalog(skill.ProfessionKey)).ToDictionary(group => group.Key, group => group.First());
        var entered = (manual?.Professions ?? []).GroupBy(profession => ProfessionKeys.ForRecipeCatalog(profession.ProfessionKey))
            .ToDictionary(group => group.Key, group => group.MaxBy(profession => profession.RecordedAt)!);
        var observed = recipes.ToLookup(recipe => recipe.ProfessionKey);
        foreach (var key in imported.Keys.Union(entered.Keys).Union(observed.Select(group => group.Key)).Order(StringComparer.Ordinal))
        {
            var skill = imported.GetValueOrDefault(key);
            var entry = entered.GetValueOrDefault(key);
            var book = observed[key].OrderByDescending(row => row.ObservedAt).FirstOrDefault();
            var bookWithRank = observed[key].Where(row => row.Rank.HasValue).MaxBy(row => row.ObservedAt);
            var known = (skill?.KnownRecipeIds ?? [])
                .Concat((manual?.Recipes ?? []).Where(recipe => ProfessionKeys.ForRecipeCatalog(recipe.ProfessionKey) == key).Select(recipe => recipe.RecipeId))
                .Concat(observed[key].Select(row => ObservedRecipeIdentity.CatalogId(key, row.Recipe))).ToHashSet();
            // Per-book timestamps prevent a scan of a different profession from re-dating an old rank.
            var useBookRank = bookWithRank is not null && (skill is null ||
                (character.ProfessionSkillLines is null && section!.Completeness != SectionCompleteness.Complete) ||
                bookWithRank.ObservedAt >= section!.ObservedAt);
            var importedRank = useBookRank ? bookWithRank?.Rank : skill?.Skill;
            var importedTime = useBookRank ? bookWithRank?.ObservedAt : skill is not null ? section!.ObservedAt : null;
            if (entry is not null && (!importedRank.HasValue || Nullable.Compare<DateTimeOffset>(entry.RecordedAt, importedTime) > 0))
            {
                yield return new(character.Id, character.Name.Value, character.Faction, key, entry.Skill, entry.MaxSkill,
                    known, Manual, entry.RecordedAt, Knowledge.Of(SectionCompleteness.Complete, entry.RecordedAt, now));
                continue;
            }

            var time = importedTime ?? book?.ObservedAt;
            var completeness = useBookRank || skill is null ? SectionCompleteness.Partial : section!.Completeness;
            yield return new(character.Id, character.Name.Value, character.Faction, key, importedRank ?? 0,
                useBookRank ? bookWithRank?.MaxRank : skill?.MaxSkill ?? book?.MaxRank, known, Imported, time, Knowledge.Of(completeness, time, now))
            {
                SkillKnown = importedRank.HasValue
            };
        }
    }
}
