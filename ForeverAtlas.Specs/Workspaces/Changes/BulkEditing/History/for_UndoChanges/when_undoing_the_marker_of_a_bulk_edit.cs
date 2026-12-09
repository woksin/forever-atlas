using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Specs.Workspaces.Changes.BulkEditing.History.for_UndoChanges.given;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Workspaces.Changes.BulkEditing.History.for_UndoChanges;

public class when_undoing_the_marker_of_a_bulk_edit : a_recorded_bulk_edit_of_two_contributed_changes
{
    CommandResult _result = null!;

    async Task Because() => _result = await scenario.Execute(new(workspace, [Marker]));

    [Fact]
    public void should_accept_the_undo() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_undo_every_member_newest_first_and_then_mark_the_bulk_edit_undone() => scenario.ShouldHaveAppendedEventsInOrder(
        newerCompensation,
        new ChangeUndone(NewerMember),
        olderCompensation,
        new ChangeUndone(OlderMember),
        new BulkEditUndone(Marker));
}
