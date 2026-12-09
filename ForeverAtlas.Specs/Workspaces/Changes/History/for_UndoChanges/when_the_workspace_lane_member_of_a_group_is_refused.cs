using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Specs.Workspaces.Changes.History.for_UndoChanges.given;

namespace ForeverAtlas.Specs.Workspaces.Changes.History.for_UndoChanges;

public class when_the_workspace_lane_member_of_a_group_is_refused : a_stream_lane_and_a_workspace_lane_source
{
    CommandResult _result = null!;

    protected override bool WorkspaceLaneRefuses => true;

    async Task Because() => _result = await scenario.Execute(command);

    [Fact]
    public void should_refuse_the_whole_group_with_the_reason_code() =>
        _result.ValidationResults.ShouldContain(validation => validation.ReasonDetail == "specs.refused");

    [Fact]
    public Task should_append_nothing() => scenario.ShouldNotHaveAppendedEvents();
}
