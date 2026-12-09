using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Exporting;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;
using ForeverAtlas.Professions.Matrix.Records;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Characters.RosterPlan.Comparison;

[ReadModel]
public record AltRosterCoverage(CharacterId Id, CharacterName Name, bool IsDemo, RosterPlan Plan,
    CharacterRole[]? CurrentRoles, RosterSkillEvidence[] CurrentSkills, RosterSkillCoverage[] Skills)
{
    const int MaximumAlternatives = 5;

    [NotAnExport("Compares planned alts with evidence in the selected workspace.")]
    public static ISubject<IEnumerable<AltRosterCoverage>> RosterCoverageInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        var roster = models.Observe<WorkspaceContents>(row => row.Id == workspaceId)
            .CombineLatest(LinkedObservations.Observe(workspaceId, models), (workspaces, characters) =>
                workspaces.FirstOrDefault(row => !row.IsDeleted) is { } workspace
                    ? OwnRoster(workspace, characters) : Array.Empty<CharacterDetail>());
        return Observable.CombineLatest(roster,
            models.Observe<CharacterRosterPlan>(row => row.WorkspaceId == workspaceId),
            models.Observe<CharacterProfessionRecords>(row => row.WorkspaceId == workspaceId),
            models.Observe<KnownRecipeObservation>(row => row.WorkspaceId == workspaceId),
            (characters, plans, records, recipes) => Compare(characters, plans, records, recipes, clock.GetUtcNow())).AsLiveQuery();
    }

    static CharacterDetail[] OwnRoster(WorkspaceContents workspace, IEnumerable<CharacterDetail> characters)
    {
        var owned = workspace.CharacterIds.ToHashSet();
        var aliases = (workspace.IdentityRoutes ?? []).Select(route => route.AliasCharacterId).ToHashSet();
        return [.. characters.Where(row => row.IsDemo == workspace.IsDemo && row.LinkedInto is null &&
                owned.Contains(row.Id.Value) && !aliases.Contains(row.Id.Value))
            .OrderBy(row => row.Name.Value, StringComparer.Ordinal).ThenBy(row => row.Id.Value)];
    }

    static IEnumerable<AltRosterCoverage> Compare(CharacterDetail[] characters, IEnumerable<CharacterRosterPlan> plans,
        IEnumerable<CharacterProfessionRecords> records, IEnumerable<KnownRecipeObservation> recipes, DateTimeOffset now)
    {
        var datedRecipes = recipes.Where(recipe => recipe.ObservedAt <= now).ToArray();
        var state = ProfessionState.From(characters, records, now, datedRecipes);
        var demoIds = characters.Where(character => character.IsDemo).Select(character => character.Id).ToHashSet();
        var latestRecipes = datedRecipes.GroupBy(recipe => (recipe.CharacterId, RosterPlan.SkillKey(recipe.ProfessionKey)))
            .ToDictionary(group => group.Key, group => group.OrderByDescending(recipe => recipe.ObservedAt).ThenBy(recipe => recipe.Id).First());
        var evidence = state.Professions.Where(profession => profession.RecordedAt is null || profession.RecordedAt <= now)
            .Select(profession => EvidenceFor(profession, latestRecipes, state.Catalog, demoIds.Contains(profession.CharacterId)))
            .GroupBy(row => (row.Id, row.Key)).Select(rows => rows.OrderByDescending(row => row.Skill.HasValue).ThenByDescending(row => row.ObservedAt).First())
            .ToArray();
        var byOwner = evidence.ToLookup(row => row.Id);
        var peersBySkill = evidence.Where(row => row.Skill is > 0 || row.Recipe is not null)
            .OrderByDescending(row => row.RecipeId.HasValue).ThenByDescending(row => row.RecipeObservedAt ?? row.ObservedAt)
            .ToLookup(row => row.Key, StringComparer.Ordinal);
        var byPlan = plans.ToDictionary(row => row.Id, row => row.Plan);

        foreach (var character in characters)
        {
            var plan = byPlan.GetValueOrDefault(character.Id, RosterPlan.Empty);
            var skills = byOwner[character.Id].ToArray();
            yield return new(character.Id, character.Name, character.IsDemo, plan, character.Roles, skills,
                [.. plan.Professions.Concat(plan.SecondarySkills).Select(key => CoverageFor(character, key, skills.FirstOrDefault(row => row.Key == key), peersBySkill[key], now))]);
        }
    }

    static RosterSkillEvidence EvidenceFor(EffectiveProfession profession, Dictionary<(CharacterId, string), KnownRecipeObservation> recipes, IRecipeLookup catalog, bool isDemo)
    {
        var key = RosterPlan.SkillKey(profession.ProfessionKey);
        var recipe = recipes.GetValueOrDefault((profession.CharacterId, key));
        var observed = recipe is null ? null : catalog.Find(ObservedRecipeIdentity.CatalogId(recipe.ProfessionKey, recipe.Recipe));
        var demo = observed is null && isDemo
            ? profession.KnownRecipeIds.Order().Select(catalog.Find).FirstOrDefault(candidate => candidate is not null)
            : null;
        var example = observed ?? demo;
        return new(profession.CharacterId, profession.CharacterName, key, profession.SkillKnown ? profession.Skill : null,
            profession.MaxSkill, profession.Source, profession.RecordedAt, example?.RecipeId, example?.Name,
            observed is not null ? recipe?.ObservedAt : demo is not null ? profession.RecordedAt : null);
    }

    static RosterSkillCoverage CoverageFor(CharacterDetail character, string key, RosterSkillEvidence? own,
        IEnumerable<RosterSkillEvidence> peers, DateTimeOffset now)
    {
        var list = CompleteListAt(character, now);
        var status = own?.Skill is > 0 ? RosterCoverageStatus.Known :
            own?.Skill is 0 ? RosterCoverageStatus.Untrained :
            own is null && list.HasValue ? RosterCoverageStatus.Missing : RosterCoverageStatus.Unknown;
        return new(key, status, own, list, status == RosterCoverageStatus.Known ? [] :
            [.. peers.Where(row => row.Id != character.Id).Take(MaximumAlternatives)]);
    }

    static DateTimeOffset? CompleteListAt(CharacterDetail character, DateTimeOffset now) => character.ProfessionSkillLines switch
    {
        { Completeness: SectionCompleteness.Complete, ObservedAt: var at } when at <= now => at,
        null when character.Professions is { Completeness: SectionCompleteness.Complete, ObservedAt: var at } && at <= now => at,
        _ => null
    };
}

public enum RosterCoverageStatus { Known, Missing, Unknown, Untrained }

public record RosterSkillCoverage(string Key, RosterCoverageStatus Status, RosterSkillEvidence? Evidence, DateTimeOffset? CompleteListAt, RosterSkillEvidence[] Alternatives);

/// <summary>Independent rank and positive recipe evidence. Neither establishes cooldown readiness.</summary>
public record RosterSkillEvidence(CharacterId Id, string CharacterName, string Key, int? Skill, int? Cap, string Source,
    DateTimeOffset? ObservedAt, int? RecipeId, string? Recipe, DateTimeOffset? RecipeObservedAt);
