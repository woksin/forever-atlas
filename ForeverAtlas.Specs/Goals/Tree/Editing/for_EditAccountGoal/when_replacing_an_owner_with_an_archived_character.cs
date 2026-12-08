using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Goals.Tree.Editing.for_EditAccountGoal;

public class when_replacing_an_owner_with_an_archived_character : Specification
{
    readonly CommandScenario<EditAccountGoal> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly AccountGoalId _goal = new(Guid.NewGuid());
    readonly CharacterId _archivedOwner = CharacterId.New();
    readonly DateTimeOffset _deadline = new(2031, 6, 1, 0, 0, 0, TimeSpan.Zero);
    readonly GoalTarget _target = new(GoalMeasure.Level, Amount: 40);

    void Establish()
    {
        _scenario.Given.ForEventSource(_workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new AccountGoalDefined(_goal, "Train", _target, [CharacterId.New()], _deadline, null, []));
        _scenario.Given.ForEventSource(_archivedOwner).Events(
            new CharacterObserved(_workspace, ImportBatchId.New(), "fixture-account", "fixture-key", "Fixture Mage",
                "Mage", "Human", 12, null, GameRegion.Unknown, GameRuleset.Unknown, DateTimeOffset.UnixEpoch, false),
            new CharacterArchived(_workspace));
    }

    Task Because() => _scenario.Execute(new(_workspace, _goal, _target, [_archivedOwner], null, KeepDeadline: true));

    [Fact]
    public Task should_record_the_replacement_without_changing_the_deadline() => _scenario.ShouldHaveAppendedEvent<EditAccountGoal, AccountGoalEdited>(
        _workspace, fact => fact.GoalId == _goal && fact.Target == _target &&
            fact.Owners is [var owner] && owner == _archivedOwner && fact.Deadline == _deadline);

    async Task Destroy() => await _scenario.DisposeAsync();
}
