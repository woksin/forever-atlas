using System.Globalization;
using ForeverAtlas.Localization;
using ForeverAtlas.Professions.Matrix;

namespace ForeverAtlas.Professions.Secondary;

/// <summary>
/// One trainer rank of a secondary profession and the skill cap it grants.
/// </summary>
public record TrainerRank(string Name, int Cap);

/// <summary>
/// A reported profession key recognised as a secondary profession or a class skill.
/// </summary>
public record SecondarySkillKind(string Key, string Name, string Category);

/// <summary>
/// What the rank rule says about one skill. Every null is unknown, never zero.
/// </summary>
public record RankStanding(string? Rank, string? NextRank, int? NextRankCap, int? PointsToCap, bool NearCap, EvidenceNote NextStep);

/// <summary>
/// Recognises Cooking, First Aid, Fishing and class skills among reported profession keys and applies the rank caps.
/// Names are the English client names only; there is no localization table, so other locales stay opaque.
/// </summary>
public static class SecondarySkillRules
{
    public const string Secondary = "secondary";
    public const string ClassSkill = "class";

    public const string RuleLabel = "Classic Era rule, unverified on Forever";

    /// <summary>How close to the cap a skill has to be before training the next rank is suggested. An app choice, not a game rule.</summary>
    public const int NearCapMargin = 10;

    public static readonly IReadOnlyList<TrainerRank> Ranks =
    [
        new("Apprentice", 75), new("Journeyman", 150), new("Expert", 225), new("Artisan", 300)
    ];

    public static readonly IReadOnlyList<SecondarySkillKind> SecondaryProfessions =
    [
        new("cooking", "Cooking", Secondary), new("first aid", "First Aid", Secondary), new("fishing", "Fishing", Secondary)
    ];

    // Listed so a reported key is recognised. A class skill is shown only for a character a source reported it for.
    static readonly IReadOnlyList<SecondarySkillKind> _classSkills =
    [
        new("lockpicking", "Lockpicking", ClassSkill), new("poisons", "Poisons", ClassSkill)
    ];

    // 356 is the Fishing skill line already used by the GatherMate2 ranking. No other skill-line id is verified in this repository.
    static readonly Dictionary<string, string> _aliases = new(StringComparer.Ordinal) { ["skill-line:356"] = "fishing" };

    const string LegacyPrefix = "legacy:";

    /// <summary>
    /// The secondary profession or class skill a reported key stands for, or null when it is a primary or unrecognised profession.
    /// </summary>
    public static SecondarySkillKind? Classify(string? professionKey)
    {
        var key = ProfessionKeys.Normalize(professionKey);
        if (key.StartsWith(LegacyPrefix, StringComparison.Ordinal)) key = key[LegacyPrefix.Length..].Trim();
        key = _aliases.GetValueOrDefault(key, key);
        return SecondaryProfessions.Concat(_classSkills).FirstOrDefault(kind => kind.Key == key);
    }

    /// <summary>
    /// Rank, distance to the cap and next training step. The rank is read off the reported maximum only; it is never guessed from the skill.
    /// </summary>
    public static RankStanding Standing(SecondarySkillKind kind, int? skill, int? maxSkill)
    {
        if (kind.Category != Secondary)
        {
            return new(null, null, null, null, false, new("professions.secondary-class-step", "Unknown. No verified rank or training data for this class skill.", []));
        }

        if (maxSkill is not { } max)
        {
            return new(null, null, null, null, false, new("professions.secondary-cap-unknown", "Unknown. The current maximum was not reported, so the rank is not known.", []));
        }

        var index = Ranks.ToList().FindIndex(rank => rank.Cap == max);
        if (index < 0)
        {
            return new(null, null, null, null, false, new("professions.secondary-cap-unmatched", $"Unknown. A maximum of {max} does not match a Classic Era rank cap.", [Number(max)]));
        }

        var rank = Ranks[index];
        var points = skill is { } current ? Math.Max(0, max - current) : (int?)null;
        if (index == Ranks.Count - 1)
        {
            return new(rank.Name, null, null, points, false, new("professions.secondary-last-rank", "No further rank under the Classic Era rule.", []));
        }

        var next = Ranks[index + 1];
        var near = points is { } left && left <= NearCapMargin;
        var step = StepTowards(rank, next, points, near);
        return new(rank.Name, next.Name, next.Cap, points, near, step);
    }

    static EvidenceNote StepTowards(TrainerRank rank, TrainerRank next, int? points, bool near) => points switch
    {
        null => new("professions.secondary-skill-unreported", $"Next rank: {next.Name} (cap {next.Cap}). The skill was not reported.", [next.Name, Number(next.Cap)]),
        0 => new("professions.secondary-at-cap", $"At the {rank.Name} cap. Train {next.Name} (cap {next.Cap}) to keep gaining skill.", [rank.Name, next.Name, Number(next.Cap)]),
        { } few when near => new("professions.secondary-near-cap", $"{few} from the {rank.Name} cap. Train {next.Name} (cap {next.Cap}) next.", [Number(few), rank.Name, next.Name, Number(next.Cap)]),
        { } many => new("professions.secondary-next-rank", $"Next rank: {next.Name} (cap {next.Cap}), {many} points below the current cap.", [next.Name, Number(next.Cap), Number(many)])
    };

    static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
