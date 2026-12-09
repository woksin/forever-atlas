using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Talents;
using ForeverAtlas.Characters.Talents.DeletingBuild;
using ForeverAtlas.Characters.Talents.History;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Characters.Talents.SavingBuild;
using ForeverAtlas.Characters.Talents.SettingTarget;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Characters.Talents.History.for_TalentPlanUndo;

public class when_deciding_the_undo_of_a_talent_plan_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly TalentBuild frost = new(new(Guid.NewGuid()), new("Frost"), []);
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch;

    static readonly CharacterDetail active = new(character, workspace, "Juniper", "Mage", "Human", 60, "Alliance", "EU", "PvE", now, false, []);
    static readonly WorkspaceContents contents = new(workspace, false, [character.Value], []);

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = now, SequenceNumber = sequence };

    // Sequence 3 saves the build, 5 makes it the target and 7 deletes it, which clears the target too.
    static TalentPlanHistory Stored()
    {
        var history = TalentPlanHistory.Reduce(new TalentBuildSaved(workspace, frost), null, At(3));
        history = TalentPlanHistory.Reduce(new TalentBuildTargetSet(workspace, frost.Id), history, At(5));
        return TalentPlanHistory.Reduce(new TalentBuildDeleted(workspace, frost.Id), history, At(7))!;
    }

    [Fact]
    public void should_restore_the_build_and_the_target_a_delete_took_away()
    {
        var history = Stored();

        var (compensation, problem) = TalentPlanUndo.Decide(workspace, character, history.Find(7)!, active, contents, history.Plans);

        problem.ShouldBeNull();
        var restored = (TalentPlanChangeRestored)compensation!;
        restored.WorkspaceId.ShouldEqual(workspace);
        restored.BuildId.ShouldEqual(frost.Id);
        TalentBuild.Same(restored.Build, frost).ShouldBeTrue();
        restored.TargetBuildId.ShouldEqual(frost.Id);
    }

    [Fact]
    public void should_restore_only_the_earlier_target_when_the_change_chose_a_target()
    {
        var history = TalentPlanHistory.Reduce(new TalentBuildTargetSet(workspace, frost.Id),
            TalentPlanHistory.Reduce(new TalentBuildSaved(workspace, frost), null, At(3)), At(5))!;

        var (compensation, problem) = TalentPlanUndo.Decide(workspace, character, history.Find(5)!, active, contents, history.Plans);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new TalentPlanChangeRestored(workspace, null, null, null));
    }

    public static TheoryData<string> Inactive => new() { "missing", "archived", "other-workspace", "not-owned", "no-workspace" };

    [Theory]
    [MemberData(nameof(Inactive))]
    public void should_refuse_with_the_talent_plan_wording_when_the_character_is_not_active(string reason)
    {
        var history = Stored();
        var found = reason switch
        {
            "missing" => null,
            "archived" => active with { RetiredAt = now },
            "other-workspace" => active with { WorkspaceId = WorkspaceId.New() },
            _ => active
        };
        var held = reason switch
        {
            "not-owned" => contents with { CharacterIds = [] },
            "no-workspace" => null,
            _ => contents
        };

        var (compensation, problem) = TalentPlanUndo.Decide(workspace, character, history.Find(7)!, found, held, history.Plans);

        compensation.ShouldBeNull();
        problem!.Message.ShouldEqual(TalentBuildCharacter.NotAvailable);
        problem.Code.ShouldBeNull();
    }

    public static TheoryData<string> Moved => new() { "no-plans", "target-moved", "build-back" };

    [Theory]
    [MemberData(nameof(Moved))]
    public void should_refuse_when_the_plans_are_no_longer_where_the_change_left_them(string reason)
    {
        var history = Stored();
        var other = new TalentBuild(new(Guid.NewGuid()), new("Fire"), []);
        var plans = reason switch
        {
            "no-plans" => null,
            "target-moved" => history.Plans with { Builds = [other], TargetBuildId = other.Id },
            _ => history.Plans with { Builds = [frost] }
        };

        var (compensation, problem) = TalentPlanUndo.Decide(workspace, character, history.Find(7)!, active, contents, plans);

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_leave_the_earlier_member_of_a_group_undoable_once_the_later_ones_are_undone()
    {
        var history = Stored();
        history.AvailabilityOf(history.Find(5)!, now).ShouldEqual(UndoAvailability.Superseded);

        // The undo plan folds the compensation and its marker as the append will, with stand-in sequence numbers.
        var after = history.After(new TalentPlanChangeRestored(workspace, frost.Id, frost, frost.Id), 100, now).Undo(7, 101);

        after.AvailabilityOf(after.Find(5)!, now).ShouldEqual(UndoAvailability.Available);
        after.AvailabilityOf(after.Find(7)!, now).ShouldEqual(UndoAvailability.Undone);
        after.AvailabilityOf(after.Find(100)!, now).ShouldEqual(UndoAvailability.NotSupported);
        var (compensation, problem) = TalentPlanUndo.Decide(workspace, character, after.Find(5)!, active, contents, after.Plans);
        problem.ShouldBeNull();
        compensation.ShouldEqual(new TalentPlanChangeRestored(workspace, null, null, null));
    }
}
