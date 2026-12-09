using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.History;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Progression.Reputation.History;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Progression.for_character_goal_histories;

/// <summary>
/// The reputation and gear goal undos share one legacy rule: the character must be active in the workspace, and the
/// goal must still be as the change left it.
/// </summary>
public class when_deciding_the_undo_of_a_goal_change
{
    public enum Source { Reputation, Gear }

    public enum Owner { Active, Missing, Retired, InAnotherWorkspace }

    // The refusal the legacy undo gave; clients show it as is.
    const string CharacterNotFound = "Character not found in this workspace.";
    const int Head = 1;

    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly CharacterId _character = CharacterId.New();
    static readonly FactionKey _faction = 9920001;
    static readonly ReputationGoal _honored = new(_faction, ReputationStanding.Honored, DateTimeOffset.UnixEpoch);
    static readonly ReputationGoal _exalted = new(_faction, ReputationStanding.Exalted, DateTimeOffset.UnixEpoch);
    static readonly GearGoal[] _earlier = [new(Head, 5001, null, DateTimeOffset.UnixEpoch, true)];
    static readonly GearGoal[] _later = [new(Head, 5003, null, DateTimeOffset.UnixEpoch, true)];

    static CharacterDetail? Character(Owner owner)
    {
        var active = new CharacterDetail(
            _character, _workspace, "Fixture Mage", null, null, 42, null, GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false, []);
        return owner switch
        {
            Owner.Active => active,
            Owner.Missing => null,
            Owner.Retired => active with { RetiredAt = DateTimeOffset.UnixEpoch },
            Owner.InAnotherWorkspace => active with { WorkspaceId = WorkspaceId.New() },
            _ => throw new ArgumentOutOfRangeException(nameof(owner))
        };
    }

    static ReputationState ReputationWith(params ReputationGoal[] goals) => new(_character, SectionCompleteness.Unknown, null, [], goals);

    static CharacterGearPlan GearWith(params GearGoal[] goals) => new(_character, [], goals);

    // Undoes a change from the earlier goal to the later one, while the goal is the later one or has moved on.
    static (object? Compensation, UndoProblem? Problem) Decide(Source source, Owner owner, bool asLeft) => source switch
    {
        Source.Reputation => ReputationGoalUndo.Decide(
            _workspace, new(3, DateTimeOffset.UnixEpoch, _faction, _honored, _exalted), Character(owner), asLeft ? ReputationWith(_exalted) : ReputationWith()),
        Source.Gear => GearGoalUndo.Decide(
            _workspace, new(3, DateTimeOffset.UnixEpoch, new(Head), _earlier, _later), Character(owner), asLeft ? GearWith(_later) : GearWith()),
        _ => throw new ArgumentOutOfRangeException(nameof(source))
    };

    [Fact]
    public void should_restore_the_earlier_reputation_goal()
    {
        var (compensation, problem) = Decide(Source.Reputation, Owner.Active, true);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new ReputationGoalRestored(_faction, _honored));
    }

    [Fact]
    public void should_restore_no_reputation_goal_when_the_change_set_the_first_one()
    {
        var (compensation, problem) = ReputationGoalUndo.Decide(
            _workspace, new(3, DateTimeOffset.UnixEpoch, _faction, null, _exalted), Character(Owner.Active), ReputationWith(_exalted));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new ReputationGoalRestored(_faction, null));
    }

    [Fact]
    public void should_restore_the_earlier_goals_of_the_gear_slot()
    {
        var (compensation, problem) = Decide(Source.Gear, Owner.Active, true);

        problem.ShouldBeNull();
        var restored = (GearGoalSlotRestored)compensation!;
        restored.Slot.ShouldEqual(Head);
        restored.Goals.SequenceEqual(_earlier).ShouldBeTrue();
    }

    [Theory]
    [InlineData(Source.Reputation, Owner.Missing)]
    [InlineData(Source.Reputation, Owner.Retired)]
    [InlineData(Source.Reputation, Owner.InAnotherWorkspace)]
    [InlineData(Source.Gear, Owner.Missing)]
    [InlineData(Source.Gear, Owner.Retired)]
    [InlineData(Source.Gear, Owner.InAnotherWorkspace)]
    public void should_refuse_for_a_character_that_is_not_active_in_the_workspace(Source source, Owner owner)
    {
        var (compensation, problem) = Decide(source, owner, true);

        compensation.ShouldBeNull();
        problem.ShouldEqual(new UndoProblem(CharacterNotFound));
    }

    [Theory]
    [InlineData(Source.Reputation)]
    [InlineData(Source.Gear)]
    public void should_refuse_when_the_goal_is_no_longer_as_the_change_left_it(Source source)
    {
        var (compensation, problem) = Decide(source, Owner.Active, false);

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }
}
