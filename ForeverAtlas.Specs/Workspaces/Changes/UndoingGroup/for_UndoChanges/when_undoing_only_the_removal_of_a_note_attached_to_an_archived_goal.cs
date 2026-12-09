using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges.given;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Workspaces.Changes.UndoingGroup.for_UndoChanges;

public class when_undoing_only_the_removal_of_a_note_attached_to_an_archived_goal : an_archived_goal_and_a_removed_place_note_attached_to_it
{
    CommandResult _result = null!;

    async Task Because() => _result = await scenario.Execute(new(workspace, [NoteRemoval]));

    [Fact]
    public void should_refuse_because_the_goal_is_gone() =>
        _result.ValidationResults.ShouldContain(validation => validation.ReasonDetail == UndoProblem.PlaceNoteGoalGone.Code);

    [Fact]
    public Task should_append_nothing() => scenario.ShouldNotHaveAppendedEvents();
}
