using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Goals.Gold;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Pace;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Goals.Tree.for_GoalPace;

public class when_estimating_goal_pace : Specification
{
    static readonly DateTimeOffset _now = new(2031, 6, 1, 0, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _owner = CharacterId.New();

    [Fact]
    void should_show_a_dated_gold_goal_behind_with_the_needed_and_observed_rates()
    {
        var target = new GoldGoal(new(Guid.NewGuid()), "Bank reserve", 50_000, _owner, _now.AddDays(50), 14, null, _now.AddDays(-8));
        var goal = Goal(new(GoalMeasure.Gold, GoldGoalId: target.Id.Value), _now.AddDays(4));
        var evidence = Evidence() with
        {
            Directory = [Character() with { CurrencyCopper = new(10_000), CurrencyCompleteness = SectionCompleteness.Complete, CurrencyObservedAt = _now }],
            Gold = new(new(_workspace, [target], false), [Cash(-8, 7000), Cash(-6, 7000), Cash(-3, 7000), Cash(-1, 7000)])
        };

        var pace = GoalPaceCalculation.Evaluate([goal], evidence, _now).Single();

        (pace.GoalId, pace.State, pace.NeededPerDay, pace.ObservedPerDay, pace.ProjectedFrom, pace.ProjectedTo)
            .ShouldEqual((goal.Id, GoalPaceState.Behind, (double?)10_000, (double?)3000, (DateTimeOffset?)_now.AddDays(40d / 3), (DateTimeOffset?)_now.AddDays(40d / 3)));
    }

    [Theory]
    [InlineData(2, 10, GoalPaceState.OnTrack, 0.3)]
    [InlineData(5, 10, GoalPaceState.Behind, 0.3)]
    [InlineData(2, null, GoalPaceState.Projected, null)]
    void should_compare_completed_level_pace_to_the_deadline_when_set(int daysPerLevel, int? deadline, GoalPaceState state, double? needed)
    {
        var goal = Goal(new(GoalMeasure.Level, Amount: 40), deadline is { } days ? _now.AddDays(days) : null);
        var evidence = Evidence() with
        {
            Directory = [Character() with { Level = 37 }],
            History = new([new(_owner, null, [Level(-2 * daysPerLevel, 35), Level(-daysPerLevel, 36), Level(0, 37)])], [])
        };

        var pace = GoalPaceCalculation.Evaluate([goal], evidence, _now).Single();

        var projected = (DateTimeOffset?)_now.AddDays(3 * daysPerLevel);
        (pace.State, pace.NeededPerDay, pace.ObservedPerDay, pace.ProjectedFrom, pace.ProjectedTo)
            .ShouldEqual((state, needed, (double?)(1d / daysPerLevel), projected, projected));
    }

    [Theory]
    [InlineData(1, ReputationStanding.Friendly, GoalPaceReason.InsufficientHistory)]
    [InlineData(2, ReputationStanding.Honored, GoalPaceReason.MissingStandingSpans)]
    void should_leave_reputation_pace_unknown_without_enough_comparable_observations(int readings, ReputationStanding target, GoalPaceReason reason)
    {
        var goal = Goal(new(GoalMeasure.Reputation, FactionId: 21, Standing: target));
        var snapshots = new[] { new ReputationSnapshot(_now, [new(21, ReputationStanding.Neutral, 500, 3000)]),
            new ReputationSnapshot(_now.AddDays(-2), [new(21, ReputationStanding.Neutral, 400, 3000)]) };
        var evidence = Evidence() with { History = new([], [new(_owner, snapshots.Take(readings).ToArray())]) };

        var pace = GoalPaceCalculation.Evaluate([goal], evidence, _now).Single();

        (pace.State, pace.Reason, pace.ProjectedFrom, pace.ProjectedTo)
            .ShouldEqual((GoalPaceState.Unknown, reason, (DateTimeOffset?)null, (DateTimeOffset?)null));
    }

    [Theory]
    [InlineData(GoalMeasure.Manual)]
    [InlineData(GoalMeasure.Collection)]
    void should_omit_pace_for_a_goal_without_a_measurable_rate(GoalMeasure measure)
    {
        var goal = Goal(new(measure), _now.AddDays(1));

        GoalPaceCalculation.Evaluate([goal], Evidence(), _now).ShouldBeEmpty();
    }

    AccountGoal Goal(GoalTarget target, DateTimeOffset? deadline = null) =>
        new(Guid.NewGuid(), "Test goal", target, [_owner], deadline, null, [], _now.AddDays(-14), null);

    GoalPaceEvidence Evidence() => new([Character()], [], [], new([], []), [], GoldPaceEvidence.Empty);

    CharacterDirectoryEntry Character() => new(_owner, _workspace, "Test character", null, null, 20, null,
        GameRegion.Unknown, GameRuleset.Unknown, _now, false);

    LedgerLine Cash(int day, long copper) => new($"cash-{day}", default, Guid.NewGuid(), _owner, _now.AddDays(day),
        default, default, copper, null);

    static JourneyMoment Level(int day, int level) => new($"level-{level}", JourneyMomentKind.LevelReached, _now.AddDays(day), null, level, null);
}
