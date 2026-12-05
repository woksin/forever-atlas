using System.Reflection;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Security;

public class when_discovering_character_and_raid_plan_queries : Specification
{
    // Legacy instance-wide direct lookups. New character reads must take the workspace explicitly.
    static readonly HashSet<string> _directLookups =
    [
        "AcquisitionForItem", "AttunementChainsForCharacter", "ForeverProgressionForCharacter", "GearPlanForCharacter",
        "ImportedQuestsForCharacter", "JourneyForCharacter", "LevelingRouteForCharacter", "LevelingStateForCharacter",
        "ProfessionRecordsByCharacter", "QuestJournalForCharacter", "QuestLogForCharacter", "ReputationForCharacter",
        "ReputationStateForCharacter", "SourcesForCharacter", "TalentsForCharacter", "TrainingNeedsForCharacter", "UpgradesForCharacter"
    ];

    [Fact]
    public void should_require_a_workspace_for_new_character_and_raid_plan_queries()
    {
        var unscoped = typeof(CharacterDetail).Assembly.GetTypes()
            .Where(type => type.IsDefined(typeof(ReadModelAttribute), false))
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(method => !_directLookups.Contains(method.Name))
            .Where(method => HasParameter(method, typeof(IReadModels)) &&
                (HasParameter(method, typeof(CharacterId)) || HasParameter(method, typeof(RaidPlanId))) &&
                !HasParameter(method, typeof(WorkspaceId)))
            .Select(method => $"{method.DeclaringType?.FullName}.{method.Name}")
            .ToArray();

        unscoped.ShouldBeEmpty();
    }

    static bool HasParameter(MethodInfo method, Type type) => method.GetParameters().Any(parameter => parameter.ParameterType == type);
}
