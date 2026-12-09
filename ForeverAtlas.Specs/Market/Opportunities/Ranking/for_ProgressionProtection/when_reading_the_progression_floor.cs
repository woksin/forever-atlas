using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Market.Opportunities.Ranking;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;

using ForeverAtlas.Specs.Infrastructure;

namespace ForeverAtlas.Specs.Market.Opportunities.Ranking.for_ProgressionProtection;

public class when_reading_the_progression_floor : Specification
{
    static readonly DateTimeOffset _now = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null, null)]
    [InlineData(true, null)]
    [InlineData(false, 0L)]
    public async Task should_treat_an_empty_goal_tree_as_zero_only_when_it_exists_and_is_not_deleted(bool? deleted, long? expected)
    {
        var workspace = WorkspaceId.New();
        var models = new InMemoryReadModels();
        if (deleted.HasValue) models.SetInstance<GoalTree>(workspace.Value, new(workspace, [], deleted.Value));

        var floor = await ProgressionProtection.Read(workspace, false, _now, models);

        floor.ShouldEqual(expected);
    }

    [Theory]
    [InlineData(0, 40, null, null)]
    [InlineData(StalenessLimits.CharacterSectionDays + 1, 40, 500L, null)]
    [InlineData(0, 41, 500L, null)]
    [InlineData(0, null, 500L, null)]
    [InlineData(StalenessLimits.CharacterSectionDays, 40, 500L, 500L)]
    public async Task should_require_recent_applicable_cost_evidence_for_the_goal(int visitAgeDays, int? requiredLevel, long? cost, long? expected)
    {
        var workspace = WorkspaceId.New();
        var models = new InMemoryReadModels();
        var character = new CharacterDetail(CharacterId.New(), workspace, "Character", null, null, 39, "Horde", "EU", "PvP", _now, false, []);
        var goal = new AccountGoal(new(Guid.NewGuid()), "Reach level 40", new(GoalMeasure.Level, Amount: 40), [character.Id], null, null, [], _now, null);
        var evidence = new ExportedTrainerVisits(ExportedTrainerVisits.CurrentVersion, SectionCompleteness.Partial, _now,
            [new("Trainer", _now.AddDays(-visitAgeDays), 1, [new("Riding", null, "unavailable", requiredLevel, cost)])]);
        models.SetInstance<GoalTree>(workspace.Value, new(workspace, [goal], false));
        models.SetRows(character);
        models.SetRows(new CharacterTrainerVisits(character.Id, workspace, evidence));

        var floor = await ProgressionProtection.Read(workspace, false, _now, models);

        floor.ShouldEqual(expected);
    }
}
