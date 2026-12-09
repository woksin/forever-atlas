using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_planning_the_same_file_twice : given.an_exported_workspace
{
    WorkspaceImportPlan _first = null!;

    void Because()
    {
        var content = Serialized();
        Plan(content);
        _first = _plan!;
        Plan(content);
    }

    [Fact]
    public void should_name_the_same_workspace() => _plan!.WorkspaceId.ShouldEqual(_first.WorkspaceId);

    [Fact]
    public void should_address_every_event_to_the_same_event_source() => _plan!.Events.Select(entry => entry.EventSourceId)
        .ShouldContainOnly(_first.Events.Select(entry => entry.EventSourceId));
}
