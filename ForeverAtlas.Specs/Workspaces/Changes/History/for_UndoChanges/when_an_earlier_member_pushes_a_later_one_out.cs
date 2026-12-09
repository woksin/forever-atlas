using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Types;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.History;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_UndoChanges;

/// <summary>
/// Both targets are undoable when the command starts, but the compensation for the newer target displaces the oldest
/// change from the shared stream window before its turn.
/// </summary>
public class when_an_earlier_member_pushes_a_later_one_out : Specification
{
    const long OldestChange = 4;
    const long NewestChange = 13;
    readonly CommandScenario<UndoChanges> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    CommandResult _result = null!;

    void Establish()
    {
        _scenario.Clock(DateTimeOffset.UnixEpoch);
        _scenario.Services.AddSingleton<IInstancesOf<IRecentChangeSource>>(
            new KnownInstancesOf<IRecentChangeSource>(new LevelingTargetChangeSource()));

        var first = CharacterId.New();
        var second = CharacterId.New();
        var batch = ImportBatchId.For(_workspace, "initial");
        _scenario.Given.ForEventSource(_workspace).Events(
            new WorkspaceCreated(new("Personal"), false),
            new WorkspaceImportIndexed(batch, [first.Value, second.Value]));
        _scenario.Given.ForEventSource(first).Events(new CharacterObserved(
            _workspace, batch, "account", "first", "First", null, null, 12, null, "eu", "forever", DateTimeOffset.UnixEpoch, false));
        _scenario.Given.ForEventSource(second).Events(new CharacterObserved(
            _workspace, batch, "account", "second", "Second", null, null, 12, null, "eu", "forever", DateTimeOffset.UnixEpoch, false));

        _scenario.Given.ForEventSource(_workspace).Events(new LevelingTargetSet(_workspace, new(first, 14, "2031-06-01")));
        for (var level = 14; level <= 22; level++)
            _scenario.Given.ForEventSource(_workspace).Events(new LevelingTargetSet(_workspace, new(second, level, "2031-06-01")));
    }

    async Task Because() => _result = await _scenario.Execute(new UndoChanges(_workspace, [OldestChange, NewestChange], [_workspace.Value]));

    async Task Destroy() => await _scenario.DisposeAsync();

    [Fact]
    public void should_refuse_the_whole_group() => _result.ShouldHaveValidationErrors();

    [Fact]
    public Task should_append_nothing() => _scenario.ShouldNotHaveAppendedEvents();
}
