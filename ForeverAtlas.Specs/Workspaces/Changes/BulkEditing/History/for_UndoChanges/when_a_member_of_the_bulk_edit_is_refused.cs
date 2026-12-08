using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Specs.Workspaces.Changes.BulkEditing.History.for_UndoChanges.given;

namespace ForeverAtlas.Specs.Workspaces.Changes.BulkEditing.History.for_UndoChanges;

public class when_a_member_of_the_bulk_edit_is_refused : a_recorded_bulk_edit_of_two_contributed_changes
{
    CommandResult _result = null!;

    protected override bool OlderMemberRefuses => true;

    async Task Because() => _result = await scenario.Execute(new(workspace, [Marker]));

    [Fact]
    public void should_refuse_the_whole_bulk_edit_with_the_reason_code() =>
        _result.ValidationResults.ShouldContain(validation => validation.ReasonDetail == "specs.refused");

    [Fact]
    public Task should_append_nothing() => scenario.ShouldNotHaveAppendedEvents();
}
