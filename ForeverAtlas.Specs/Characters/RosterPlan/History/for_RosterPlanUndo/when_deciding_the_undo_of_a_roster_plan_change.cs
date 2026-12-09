using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.RosterPlan.History;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;
using Plan = ForeverAtlas.Characters.RosterPlan.RosterPlan;

namespace ForeverAtlas.Specs.Characters.RosterPlan.History.for_RosterPlanUndo;

public class when_deciding_the_undo_of_a_roster_plan_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly Plan crafter = new(["Alchemy"], [], [CharacterRole.Crafter]);
    static readonly Plan banker = new([], [], [CharacterRole.Banker]);
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch;

    static readonly CharacterDetail active = new(character, workspace, "Juniper", "Mage", "Human", 60, "Alliance", "EU", "PvE", now, false, []);
    static readonly WorkspaceContents contents = new(workspace, false, [character.Value], []);

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = now, SequenceNumber = sequence };

    // Sequence 3 sets the crafter plan and 5 replaces it with the banker plan.
    static RosterPlanHistory Stored(Plan first)
    {
        var history = RosterPlanHistory.Reduce(new RosterPlanSet(workspace, first), null, At(3));
        return RosterPlanHistory.Reduce(new RosterPlanSet(workspace, banker), history, At(5))!;
    }

    static CharacterRosterPlan Current(Plan plan) => new(character, workspace, plan);

    [Fact]
    public void should_restore_the_plan_before_the_change()
    {
        var history = Stored(crafter);

        var (compensation, problem) = RosterPlanUndo.Decide(workspace, history, history.Find(5)!, active, contents, Current(banker));

        problem.ShouldBeNull();
        var restored = (RosterPlanRestored)compensation!;
        restored.WorkspaceId.ShouldEqual(workspace);
        ReferenceEquals(restored.Plan, crafter).ShouldBeTrue();
    }

    [Fact]
    public void should_restore_an_empty_plan_when_the_change_entered_the_first_one()
    {
        var history = RosterPlanHistory.Reduce(new RosterPlanSet(workspace, crafter), null, At(3))!;

        var (compensation, problem) = RosterPlanUndo.Decide(workspace, history, history.Find(3)!, active, contents, Current(crafter));

        problem.ShouldBeNull();
        ((RosterPlanRestored)compensation!).Plan.IsEmpty.ShouldBeTrue();
    }

    public static TheoryData<string> Uneditable => new() { "missing", "archived", "linked", "other-workspace", "not-owned", "alias", "no-workspace" };

    [Theory]
    [MemberData(nameof(Uneditable))]
    public void should_refuse_with_the_roster_plan_wording_when_the_character_cannot_be_edited(string reason)
    {
        var history = Stored(crafter);
        var found = reason switch
        {
            "missing" => null,
            "archived" => active with { RetiredAt = now },
            "linked" => active with { LinkedInto = new CharacterId(Guid.NewGuid()) },
            "other-workspace" => active with { WorkspaceId = WorkspaceId.New() },
            _ => active
        };
        var held = reason switch
        {
            "not-owned" => contents with { CharacterIds = [] },
            "alias" => contents with { IdentityRoutes = [new CharacterIdentityRoute(character.Value, Guid.NewGuid())] },
            "no-workspace" => null,
            _ => contents
        };

        var (compensation, problem) = RosterPlanUndo.Decide(workspace, history, history.Find(5)!, found, held, Current(banker));

        compensation.ShouldBeNull();
        problem!.Message.ShouldEqual(Plan.CharacterUnavailable);
        problem.Code.ShouldBeNull();
    }

    public static TheoryData<string> Moved => new() { "no-plan", "other-workspace", "changed" };

    [Theory]
    [MemberData(nameof(Moved))]
    public void should_refuse_when_the_plan_is_no_longer_where_the_history_left_it(string reason)
    {
        var history = Stored(crafter);
        var current = reason switch
        {
            "no-plan" => null,
            "other-workspace" => new CharacterRosterPlan(character, WorkspaceId.New(), banker),
            _ => Current(crafter)
        };

        var (compensation, problem) = RosterPlanUndo.Decide(workspace, history, history.Find(5)!, active, contents, current);

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_leave_the_earlier_member_of_a_group_undoable_once_the_later_one_is_undone()
    {
        var history = Stored(crafter);
        history.AvailabilityOf(history.Find(3)!, now).ShouldEqual(UndoAvailability.Superseded);

        // The undo plan folds the compensation and its marker as the append will, with stand-in sequence numbers.
        var after = history.After(new RosterPlanRestored(workspace, crafter), 100, now).Undo(5, 101);

        after.AvailabilityOf(after.Find(3)!, now).ShouldEqual(UndoAvailability.Available);
        after.AvailabilityOf(after.Find(5)!, now).ShouldEqual(UndoAvailability.Undone);
        after.AvailabilityOf(after.Find(100)!, now).ShouldEqual(UndoAvailability.NotSupported);
        var (compensation, problem) = RosterPlanUndo.Decide(workspace, after, after.Find(3)!, active, contents, Current(crafter));
        problem.ShouldBeNull();
        ((RosterPlanRestored)compensation!).Plan.IsEmpty.ShouldBeTrue();
    }
}
