using System.Reactive.Linq;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Professions.Matrix.SkillLines;

public record ProfessionSkillLine(string Name, string Header, int Skill, int MaxSkill)
{
    internal string Key => ProfessionKeys.ForRecipeCatalog($"legacy:{Name}");

    internal bool IsValid() => IsPlain(Name) && IsPlain(Header) && Skill >= 0 && MaxSkill >= 0;

    static bool IsPlain(string? text) => !string.IsNullOrWhiteSpace(text) && text.Length <= 96 &&
        !text.Any(character => char.IsControl(character) || character == '|');
}

public record ExportedProfessionSkillLines(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    ProfessionSkillLine[] Lines)
{
    public const int CurrentVersion = 1;
    public const int MaximumLines = 64;

    internal bool IsValid() => Version == CurrentVersion && Completeness is SectionCompleteness.Partial or SectionCompleteness.Complete &&
        ObservedAt > DateTimeOffset.UnixEpoch && Lines is { Length: <= MaximumLines } &&
        Lines.All(line => line is not null && line.IsValid()) && Lines.DistinctBy(line => line.Name, StringComparer.Ordinal).Count() == Lines.Length;
}

public record ProfessionSkillLineSection(SectionCompleteness Completeness, DateTimeOffset ObservedAt, ProfessionSkillLine[] Lines)
{
    internal ExportedProfessionSkillLines ToExport() => new(ExportedProfessionSkillLines.CurrentVersion, Completeness, ObservedAt, Lines);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("profession-skill-lines-observed")]
public record ProfessionSkillLinesObserved(ImportBatchId ImportBatchId, ExportedProfessionSkillLines Evidence);

[ReadModel]
public record CharacterProfessionLine(CharacterId CharacterId, string CharacterName, bool IsDemo, string Name, string? Header, int Skill, int? MaxSkill, bool HasRecipeCatalog)
{
    public static ISubject<IEnumerable<CharacterProfessionLine>> ProfessionLinesInWorkspace(
        WorkspaceId workspaceId, CharacterId? characterId, bool includeCatalog, IReadModels models)
    {
        var roster = LinkedObservations.Observe(workspaceId, models)
            .Select(rows => characterId is null ? rows : rows.Where(row => row.Id == characterId));
        return (includeCatalog
            ? roster.CombineLatest(models.Observe<KnownRecipeObservation>(row => row.WorkspaceId == workspaceId), (rows, recipes) => LinesFrom(rows, CatalogKeys(recipes)))
            : roster.Select(rows => LinesFrom(rows, new HashSet<string>()))).AsLiveQuery();
    }

    static HashSet<string> CatalogKeys(IEnumerable<KnownRecipeObservation> recipes) => recipes
        .Select(recipe => ProfessionKeys.ForRecipeCatalog(recipe.ProfessionKey)).ToHashSet(StringComparer.Ordinal);

    static bool HasCatalog(CharacterDetail character, HashSet<string> catalog, string key) => catalog.Contains(key) ||
        (character.IsDemo && SyntheticCatalog.Recipes.Any(recipe => recipe.ProfessionKey == key));

    static IEnumerable<CharacterProfessionLine> LinesFrom(IEnumerable<CharacterDetail> characters, HashSet<string> catalog) =>
        characters.OrderBy(character => character.Name.Value, StringComparer.Ordinal).SelectMany(character => LinesFor(character, catalog));

    static IEnumerable<CharacterProfessionLine> LinesFor(CharacterDetail character, HashSet<string> catalog) => character.ProfessionSkillLines is { } observed
        ? observed.Lines.Select(line => Line(character, line.Name, line.Header, line.Skill, line.MaxSkill, HasCatalog(character, catalog, line.Key)))
        : (character.Professions is { Completeness: not SectionCompleteness.Unknown } legacy ? legacy.Skills : [])
            .Select(skill => Line(character, skill.ProfessionKey, null, skill.Skill, skill.MaxSkill,
                HasCatalog(character, catalog, ProfessionKeys.ForRecipeCatalog(skill.ProfessionKey))));

    static CharacterProfessionLine Line(CharacterDetail character, string name, string? header, int skill, int? maxSkill, bool hasCatalog) =>
        new(character.Id, character.Name.Value, character.IsDemo, name, header, skill, maxSkill, hasCatalog);
}
