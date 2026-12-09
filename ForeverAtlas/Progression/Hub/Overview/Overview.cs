using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.Upgrades;
using ForeverAtlas.Progression.Leveling.Route;
using ForeverAtlas.Progression.Quests.Attunements;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Progression.Raids.Readiness;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Progression.Training.Needs;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Hub.Overview;

/// <summary>
/// The progression hub of a workspace: one card per character and the raid plans that have not passed. Everything on it is
/// computed from the same rules as the detail queries; counts of things that were never observed are reported as unknown.
/// </summary>
[ReadModel]
public record ProgressionOverview(
    WorkspaceId WorkspaceId,
    IEnumerable<CharacterProgressCard> Characters,
    IEnumerable<UpcomingRaid> Raids,
    DateTimeOffset ComputedAt,
    CatalogVersion Catalog)
{
    public static async Task<ProgressionOverview> OverviewForWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        var characters = await WorkspaceCharacters.In(workspaceId, rm);
        var cards = new List<CharacterProgressCard>();
        foreach (var character in characters)
        {
            if (await CharacterFacts.Load(character.Id, rm) is not { } facts)
            {
                continue;
            }

            var build = facts.GearPlan?.Builds.FirstOrDefault(candidate => candidate.Active && !candidate.Retired);
            var custom = build is not null && Guid.TryParse(build.WeightSetKey, out var id) ? await rm.GetInstanceById<Gear.WeightSets.StatWeightSet>(id) : null;
            var alts = characters.Where(other => other.Id != character.Id && other.IsDemo == character.IsDemo).ToArray();
            cards.Add(ProgressionCards.For(facts, GearComparison.Build(facts, alts, GearComparison.WeightsFor(build, custom)), now));
        }

        var raids = new List<UpcomingRaid>();
        foreach (var plan in (await RaidPlan.In(workspaceId, rm)).Where(plan => !plan.Cancelled && plan.PlannedAt >= now))
        {
            var readiness = await RaidReadinessRules.For(plan, rm, now);
            raids.Add(new(
                plan.Id,
                plan.Content,
                plan.ContentName?.Value ?? string.Empty,
                plan.PlannedAt,
                plan.TimeZoneId,
                readiness.Characters.Count(),
                readiness.Characters.Count(character => character.Overall == ReadinessState.Ready),
                readiness.Characters.Count(character => character.Overall == ReadinessState.NotReady),
                readiness.Characters.Count(character => character.Overall is ReadinessState.Unknown or ReadinessState.Open)));
        }

        return new(workspaceId, cards, raids, now, FixtureCatalog.Version);
    }
}

/// <summary>
/// One character on the hub. A null count means the section behind it was not observed.
/// </summary>
public record CharacterProgressCard(
    CharacterId CharacterId,
    CharacterName Name,
    bool IsDemo,
    int? Level,
    string? Class,
    GearRole? BuildRole,
    string? BuildStage,
    string? WeightSetName,
    int OpenGearGoals,
    int? RecommendedUpgrades,
    string? TopUpgrade,
    string? NextStep,
    int RouteSteps,
    int AttunementsTotal,
    int? AttunementsComplete,
    int ReputationGoals,
    int? ReputationGoalsReached,
    int? TrainingAvailable,
    IEnumerable<string> NextSteps,
    IEnumerable<string> Unknown);

public record UpcomingRaid(
    RaidPlanId RaidPlanId,
    ContentKey Content,
    string ContentName,
    DateTimeOffset PlannedAt,
    string? TimeZoneId,
    int Characters,
    int Ready,
    int NotReady,
    int Undetermined);

public static class ProgressionCards
{
    public static CharacterProgressCard For(CharacterFacts facts, UpgradeCandidates upgrades, DateTimeOffset now)
    {
        var character = facts.Character;
        var route = LevelingRouter.Build(facts, now);
        var training = TrainingNeeds.Build(facts);
        var recommended = upgrades.Slots.SelectMany(slot => slot.Candidates.Where(candidate => candidate.Recommended).Take(1)
            .Select(candidate => (Slot: slot, Candidate: candidate)))
            .OrderByDescending(pair => pair.Candidate.Delta)
            .ToArray();
        var scored = upgrades.Weights is not null && facts.EquipmentCompleteness != SectionCompleteness.Unknown;
        var openGoals = facts.GearPlan?.Goals.Count(goal => goal.Open) ?? 0;
        var attunementObserved = (facts.Attunement?.Completeness ?? SectionCompleteness.Unknown) != SectionCompleteness.Unknown;
        var reputationObserved = (facts.Standing?.Completeness ?? SectionCompleteness.Unknown) != SectionCompleteness.Unknown;
        var goals = facts.Standing?.Goals.ToArray() ?? [];
        var first = route.Steps.FirstOrDefault();

        var unknown = new List<string>();
        if (facts.EquipmentCompleteness == SectionCompleteness.Unknown)
        {
            unknown.Add("Equipment not observed");
        }

        if (route.QuestCompleteness == SectionCompleteness.Unknown)
        {
            unknown.Add("Quests not observed");
        }

        if (!attunementObserved)
        {
            unknown.Add("Attunements not observed");
        }

        if (!reputationObserved)
        {
            unknown.Add("Reputation not observed");
        }

        if (character.Level is null)
        {
            unknown.Add("Level not observed");
        }

        var next = new List<string>();
        if (upgrades.Weights is null)
        {
            next.Add("Select a target build to score gear");
        }
        else if (recommended.Length > 0)
        {
            next.Add($"Gear: {recommended[0].Candidate.Name} for {recommended[0].Slot.SlotName}");
        }

        if (first is not null)
        {
            next.Add($"Leveling: {first.Name} ({first.Zone})");
        }

        var availableTraining = training.Needs.Count(need => need.State == TrainingNeedState.Available);
        if (character.Level is not null && availableTraining > 0)
        {
            next.Add($"Training: {availableTraining} entries meet their requirements");
        }

        return new(
            character.Id,
            character.Name,
            character.IsDemo,
            character.Level,
            character.Class,
            upgrades.Weights?.Role,
            upgrades.Weights?.Stage,
            upgrades.Weights?.Name,
            openGoals,
            scored ? recommended.Length : null,
            scored && recommended.Length > 0 ? recommended[0].Candidate.Name : null,
            first?.Name,
            route.Steps.Count(),
            FixtureCatalog.Attunements.Count,
            attunementObserved
                ? FixtureCatalog.Attunements.Count(attunement => AttunementRules.StateOf(facts.Attunement, attunement.Key.Value) == AttunementState.Complete)
                : null,
            goals.Length,
            reputationObserved
                ? goals.Count(goal => ReputationEstimates.StandingOf(facts.Standing, goal.Faction.Value) is var standing &&
                    standing != ReputationStanding.Unknown && standing >= goal.Target)
                : null,
            character.Level is null ? null : availableTraining,
            next,
            unknown);
    }
}
