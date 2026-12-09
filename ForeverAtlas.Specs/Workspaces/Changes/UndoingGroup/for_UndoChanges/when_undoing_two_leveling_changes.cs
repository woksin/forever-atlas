using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges.given;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges;

public class when_undoing_two_leveling_changes : two_retained_leveling_changes
{
    CommandResult _result = null!;

    async Task Because() => _result = await scenario.Execute(command);

    [Fact]
    public void should_accept_the_older_undo_against_the_state_left_by_the_newer_one() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_append_both_compensations_and_markers_newest_first() => scenario.ShouldHaveAppendedEventsInOrder(
        new LevelingTargetSet(workspace, firstTarget),
        new StreamChangeUndone(SecondChange),
        new LevelingTargetCleared(workspace, character),
        new StreamChangeUndone(FirstChange));

    [Fact]
    public void should_write_only_to_the_workspace_stream() => scenario.AppendedEvents
        .All(entry => entry.Event.Context.EventSourceId == (EventSourceId)workspace).ShouldBeTrue();
}
