using System.Reflection;
using Cratis.Arc.Queries.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Security;

public class when_discovering_character_and_raid_plan_queries : Specification
{
    // ID-only owner operations admitted by ADR 0276. An unrelated method with the same name is not exempt.
    static readonly string[] _instanceWideQueries =
    [
        "ForeverAtlas.Characters.Journey.Timeline.CharacterJourney.JourneyForCharacter",
        "ForeverAtlas.Characters.Roster.Sources.SectionSourceComparison.SourcesForCharacter",
        "ForeverAtlas.Characters.Talents.Observing.CharacterTalents.TalentsForCharacter",
        "ForeverAtlas.Professions.Matrix.Records.CharacterProfessionRecords.ProfessionRecordsByCharacter",
        "ForeverAtlas.Progression.ForeverMechanics.Observing.CharacterForeverProgression.ForeverProgressionForCharacter",
        "ForeverAtlas.Progression.Gear.Acquisition.AcquisitionGraph.AcquisitionForItem",
        "ForeverAtlas.Progression.Gear.Plan.CharacterGearPlan.GearPlanForCharacter",
        "ForeverAtlas.Progression.Gear.Upgrades.UpgradeCandidates.UpgradesForCharacter",
        "ForeverAtlas.Progression.Leveling.Route.LevelingState.LevelingStateForCharacter",
        "ForeverAtlas.Progression.Leveling.Route.LevelingRoute.LevelingRouteForCharacter",
        "ForeverAtlas.Progression.Quests.Attunements.AttunementChains.AttunementChainsForCharacter",
        "ForeverAtlas.Progression.Quests.Imported.ImportedQuestProgress.ImportedQuestsForCharacter",
        "ForeverAtlas.Progression.Quests.Journal.QuestJournal.QuestJournalForCharacter",
        "ForeverAtlas.Progression.Quests.Journal.QuestLog.QuestLogForCharacter",
        "ForeverAtlas.Progression.Reputation.Progress.ReputationState.ReputationStateForCharacter",
        "ForeverAtlas.Progression.Reputation.Progress.ReputationProgress.ReputationForCharacter",
        "ForeverAtlas.Progression.Training.Needs.TrainingNeeds.TrainingNeedsForCharacter"
    ];

    [Fact]
    public void should_require_a_workspace_for_new_character_and_raid_plan_queries()
    {
        var unscoped = typeof(CharacterDetail).Assembly.GetTypes()
            .Where(type => type.IsDefined(typeof(ReadModelAttribute), false))
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(method => (HasParameter(method, typeof(CharacterId)) || HasParameter(method, typeof(RaidPlanId))) &&
                !method.GetParameters().Any(parameter => parameter.ParameterType == typeof(WorkspaceId) && !parameter.IsOptional))
            .Select(method => $"{method.DeclaringType?.FullName}.{method.Name}")
            .Order(StringComparer.Ordinal)
            .ToArray();

        // Exact inventory: this also detects an additional overload or a stale exception.
        unscoped.ShouldEqual(_instanceWideQueries.Order(StringComparer.Ordinal).ToArray());
    }

    static bool HasParameter(MethodInfo method, Type type) => method.GetParameters().Any(parameter =>
        parameter.ParameterType == type || Nullable.GetUnderlyingType(parameter.ParameterType) == type);
}
