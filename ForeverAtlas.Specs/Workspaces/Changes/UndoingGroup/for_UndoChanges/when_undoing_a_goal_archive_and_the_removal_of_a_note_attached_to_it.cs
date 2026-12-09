using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges.given;

namespace ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges;

public class when_undoing_a_goal_archive_and_the_removal_of_a_note_attached_to_it : an_archived_goal_and_a_removed_place_note_attached_to_it
{
    CommandResult _result = null!;

    async Task Because() => _result = await scenario.Execute(new(workspace, [NoteRemoval, GoalArchive]));

    [Fact]
    public void should_put_the_note_back_on_the_goal_the_same_group_restores() => _result.ShouldBeSuccessful();

    [Fact]
    public void should_append_a_compensation_and_a_marker_for_each_change_on_the_workspace_stream()
    {
        scenario.AppendedEvents.Count().ShouldEqual(4);
        scenario.AppendedEvents.All(entry => entry.Event.Context.EventSourceId == (EventSourceId)workspace).ShouldBeTrue();
    }
}
