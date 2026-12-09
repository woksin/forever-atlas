using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Progression.Leveling.Ordering;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Progression.Leveling.Ordering.for_SetLevelingQueueOrder;

public class when_the_order_is_unchanged_and_a_character_retires_before_commit : Specification
{
    readonly CommandScenario<SetLevelingQueueOrder> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _character = CharacterId.New();
    CommandResult _result = null!;

    void Establish()
    {
        var observedAt = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false), new LevelingQueueOrderSet([_character]));
        _scenario.Given.ForEventSource(_character).Events(new CharacterObserved(
            _workspace, ImportBatchId.For(_workspace, "initial"), "account", "alt", "Alt", null, null, 12, null, "eu", "forever", observedAt, false));
        _scenario.AppendConcurrently(_character, new CharacterArchived(_workspace));
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, [_character]));

    [Fact]
    public void should_accept_the_no_op() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_not_append_the_order_again() => _scenario.ShouldNotHaveAppendedEvents();

    [Fact]
    public async Task should_leave_the_competing_retirement_in_history() =>
        (await _scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, _character))
            .ShouldContain(entry => entry.Content is CharacterArchived);

    async Task Destroy() => await _scenario.DisposeAsync();
}
