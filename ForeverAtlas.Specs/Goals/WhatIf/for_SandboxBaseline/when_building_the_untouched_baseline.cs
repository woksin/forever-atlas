using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Pace;
using ForeverAtlas.Goals.WhatIf;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Goals.WhatIf.for_SandboxBaseline;

public class when_building_the_untouched_baseline : Specification
{
    readonly DateTimeOffset _now = new(2031, 6, 1, 0, 0, 0, TimeSpan.Zero);
    SandboxBaseline _baseline;
    GoalPace _expected;
    GoalPaceEvidence _evidence;
    AccountGoal _goal;

    void Establish()
    {
        var owner = CharacterId.New();
        var character = new CharacterDirectoryEntry(owner, WorkspaceId.New(), "Test character", null, null, 37, null,
            GameRegion.Unknown, GameRuleset.Unknown, _now, false);
        _goal = new(new(Guid.NewGuid()), "Reach level 40", new(GoalMeasure.Level, Amount: 40), [owner],
            _now.AddDays(10), null, [], _now.AddDays(-14), null);
        var journey = new CharacterJourney(owner, null,
        [
            new("35", JourneyMomentKind.LevelReached, _now.AddDays(-5), null, 35, null),
            new("36", JourneyMomentKind.LevelReached, _now.AddDays(-3), null, 36, null),
            new("37", JourneyMomentKind.LevelReached, _now, null, 37, null)
        ]);
        _evidence = new([character], [], [], new([journey], []), [], GoldPaceEvidence.Empty);
        _expected = GoalPaceCalculation.Evaluate([_goal], _evidence, _now).Single();
    }

    void Because() => _baseline = SandboxBaseline.Build([_goal], _evidence, new(false, [], []), _now);

    [Fact]
    void should_keep_both_goal_pace_dates()
    {
        var projection = _baseline.TreeGoals.Single();
        projection.ProjectedFrom.ShouldNotBeNull();
        projection.ProjectedTo.ShouldNotBeNull();
        (projection.Id, projection.ProjectedFrom, projection.ProjectedTo)
            .ShouldEqual((_expected.GoalId, _expected.ProjectedFrom, _expected.ProjectedTo));
    }
}
