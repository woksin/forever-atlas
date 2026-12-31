using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Localization;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Professions.Secondary.Overview;

/// <summary>
/// Secondary professions and reported class skills per character, with the Classic Era rank caps and the next training step.
/// Computed from the same imported and manual profession records as the profession matrix; nothing is stored.
/// </summary>
[ReadModel]
public record SecondarySkills(
    bool IsDemo,
    EvidenceNote RuleLabel,
    int NearCapMargin,
    IEnumerable<TrainerRank> Ranks,
    IEnumerable<SecondarySkillKind> Columns,
    IEnumerable<SecondaryCharacter> Characters,
    IEnumerable<EvidenceNote> Blocked)
{
    static readonly EvidenceNote[] _blocked =
    [
        new("professions.secondary-addon-unavailable", "Fishing and Lockpicking have no Trade Skill or Craft window, so the Forever Atlas addon never reports them. They appear only from another importer or a manual entry.", []),
        new("professions.secondary-english-names", "Skill names are matched in English only. A client in another language reports names this screen does not recognise.", []),
        new("professions.secondary-unverified-training", "Trainer locations, training costs, level and skill requirements, and recipes for these skills are not verified and are not shown.", []),
        new("professions.secondary-unverified-class-skill", "Class skill caps and ranks are not verified. A class skill shows only the reported skill and maximum.", []),
        new("professions.secondary-bagsync-unavailable", "The BagSync importer does not read professions.", [])
    ];

    public static async Task<SecondarySkills> SecondarySkillsForWorkspace(WorkspaceId workspaceId, IReadModels rm, AccountSnapshots snapshots)
    {
        var snapshot = await snapshots.Read(workspaceId, rm);
        var state = await ProfessionState.Load(workspaceId, snapshot, rm);
        var skills = From(state).ToLookup(skill => skill.CharacterId);
        var reportedClassSkills = skills.SelectMany(group => group).Where(skill => skill.Category == SecondarySkillRules.ClassSkill)
            .Select(skill => new SecondarySkillKind(skill.SkillKey, skill.Name, skill.Category)).Distinct().OrderBy(kind => kind.Key, StringComparer.Ordinal);
        var characters = snapshot.Characters.Select(character => new SecondaryCharacter(
            character.Id,
            character.Name.Value,
            character.Professions?.Completeness ?? SectionCompleteness.Unknown,
            character.Professions?.ObservedAt,
            [.. skills[character.Id]]));
        return new(
            snapshot.IsDemo, new("professions.secondary-rank-rule", SecondarySkillRules.RuleLabel, []), SecondarySkillRules.NearCapMargin, SecondarySkillRules.Ranks,
            [.. SecondarySkillRules.SecondaryProfessions, .. reportedClassSkills], [.. characters], _blocked);
    }

    /// <summary>
    /// The secondary and class skills among the effective professions. Two reported keys for one skill collapse to the one with a known, newest skill.
    /// </summary>
    internal static IEnumerable<SecondarySkill> From(ProfessionState state) =>
        state.Professions
            .Select(profession => (Profession: profession, Kind: SecondarySkillRules.Classify(profession.ProfessionKey)))
            .Where(entry => entry.Kind is not null)
            .GroupBy(entry => (entry.Profession.CharacterId, entry.Kind!.Key))
            .Select(group => group.OrderByDescending(entry => entry.Profession.SkillKnown)
                .ThenByDescending(entry => entry.Profession.RecordedAt ?? DateTimeOffset.MinValue)
                .ThenBy(entry => entry.Profession.ProfessionKey, StringComparer.Ordinal).First())
            .Select(entry => SkillFrom(entry.Profession, entry.Kind!))
            .OrderBy(skill => skill.CharacterName, StringComparer.Ordinal).ThenBy(skill => skill.SkillKey, StringComparer.Ordinal);

    static SecondarySkill SkillFrom(EffectiveProfession profession, SecondarySkillKind kind)
    {
        int? skill = profession.SkillKnown ? profession.Skill : null;
        var standing = SecondarySkillRules.Standing(kind, skill, profession.MaxSkill);
        return new(
            profession.CharacterId, profession.CharacterName, kind.Key, kind.Name, kind.Category, profession.ProfessionKey,
            skill, profession.MaxSkill, profession.Source, profession.RecordedAt, profession.Knowledge,
            standing.Rank, standing.NextRank, standing.NextRankCap, standing.PointsToCap, standing.NearCap, standing.NextStep);
    }
}

public record SecondaryCharacter(
    CharacterId CharacterId,
    string CharacterName,
    SectionCompleteness ImportCompleteness,
    DateTimeOffset? ImportObservedAt,
    IEnumerable<SecondarySkill> Skills);

/// <summary>
/// One secondary profession or class skill of one character. A null skill, maximum or rank is unknown.
/// </summary>
/// <param name="CharacterId">The character.</param>
/// <param name="CharacterName">The character's name.</param>
/// <param name="SkillKey">The recognised skill, for example <c>cooking</c>.</param>
/// <param name="Name">The English display name of the skill.</param>
/// <param name="Category">Either <c>secondary</c> or <c>class</c>.</param>
/// <param name="ReportedKey">The profession key as the importer or the manual entry reported it.</param>
/// <param name="Skill">The reported skill.</param>
/// <param name="MaxSkill">The reported current maximum.</param>
/// <param name="Source">Either <c>import</c> or <c>manual</c>.</param>
/// <param name="RecordedAt">When the value was observed or entered.</param>
/// <param name="Knowledge">Known, stale or unknown.</param>
/// <param name="Rank">The trainer rank matching the reported maximum under the Classic Era rule.</param>
/// <param name="NextRank">The rank after it, when there is one.</param>
/// <param name="NextRankCap">The cap of the next rank.</param>
/// <param name="PointsToCap">Points left below the current maximum.</param>
/// <param name="NearCap">True when the skill is within the margin of a cap that a further rank raises.</param>
/// <param name="NextStep">The next training step in words, or why it is unknown.</param>
public record SecondarySkill(
    CharacterId CharacterId,
    string CharacterName,
    string SkillKey,
    string Name,
    string Category,
    string ReportedKey,
    int? Skill,
    int? MaxSkill,
    string Source,
    DateTimeOffset? RecordedAt,
    string Knowledge,
    string? Rank,
    string? NextRank,
    int? NextRankCap,
    int? PointsToCap,
    bool NearCap,
    EvidenceNote NextStep);
