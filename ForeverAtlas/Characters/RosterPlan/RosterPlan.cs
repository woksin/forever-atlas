using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Secondary;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.RosterPlan;

/// <summary>The player's intended coverage for one alt, separate from observations and current role tags.</summary>
public record RosterPlan(string[] Professions, string[] SecondarySkills, CharacterRole[] Roles)
{
    public const int MaximumSkillsPerGroup = 16;
    public const int MaximumSkillLength = 96;
    internal static readonly RosterPlan Empty = new([], [], []);
    internal const string CharacterUnavailable = "Choose an active character in this workspace.";

    internal bool IsEmpty => Professions.Length == 0 && SecondarySkills.Length == 0 && Roles.Length == 0;

    internal static bool IsValid(RosterPlan? plan) => plan is not null && CharacterRolesSet.IsValid(plan.Roles) &&
        ValidSkills(plan.Professions) && ValidSkills(plan.SecondarySkills) &&
        !plan.Professions.Select(SkillKey).Intersect(plan.SecondarySkills.Select(SkillKey), StringComparer.Ordinal).Any();

    static bool ValidSkills(string[]? skills) => skills is { Length: <= MaximumSkillsPerGroup } &&
        skills.All(skill => !string.IsNullOrWhiteSpace(skill) && skill.Length <= MaximumSkillLength &&
            !skill.Any(char.IsControl) && SkillKey(skill).Length > 0) &&
        skills.Select(SkillKey).Distinct(StringComparer.Ordinal).Count() == skills.Length;

    // Follow the matrix's named keys and the secondary view's explicit aliases; no translation or skill-id guesses.
    internal static string SkillKey(string skill)
    {
        var key = ProfessionKeys.ForRecipeCatalog(skill);
        while (key.StartsWith("legacy:", StringComparison.Ordinal)) key = key[7..].Trim();
        return SecondarySkillRules.Classify(key)?.Key ?? key;
    }

    internal RosterPlan Canonical() => new(
        [.. Professions.Select(SkillKey).Order(StringComparer.Ordinal)],
        [.. SecondarySkills.Select(SkillKey).Order(StringComparer.Ordinal)],
        [.. Roles.Order()]);

    internal bool SameAs(RosterPlan? other) => other is null ? IsEmpty :
        Professions.SequenceEqual(other.Professions) && SecondarySkills.SequenceEqual(other.SecondarySkills) && Roles.SequenceEqual(other.Roles);

    internal static bool CanEdit(WorkspaceId workspaceId, CharacterId id, CharacterDetail? character, WorkspaceContents? workspace) =>
        character is { RetiredAt: null, LinkedInto: null } && character.WorkspaceId == workspaceId && workspace is { } && workspace.Id == workspaceId &&
        WorkspaceContents.OwnsCharacter(workspace, id) && !(workspace.IdentityRoutes ?? []).Any(route => route.AliasCharacterId == id.Value);
}
