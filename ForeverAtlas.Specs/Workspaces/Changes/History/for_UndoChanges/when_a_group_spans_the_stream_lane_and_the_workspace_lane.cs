using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Specs.Workspaces.Changes.History.for_UndoChanges.given;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_UndoChanges;

public class when_a_group_spans_the_stream_lane_and_the_workspace_lane : a_stream_lane_and_a_workspace_lane_source
{
    CommandResult _result = null!;

    async Task Because() => _result = await scenario.Execute(command);

    [Fact]
    public void should_accept_the_group_as_one_result() => _result.ShouldBeSuccessful();

    [Fact]
    public Task should_append_each_compensation_with_the_marker_of_its_lane_newest_first() => scenario.ShouldHaveAppendedEventsInOrder(
        workspaceLaneCompensation,
        new ChangeUndone(WorkspaceLaneChange),
        streamLaneCompensation,
        new StreamChangeUndone(StreamLaneChange));
}
