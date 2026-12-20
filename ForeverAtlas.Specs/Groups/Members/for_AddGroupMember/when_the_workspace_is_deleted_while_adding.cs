using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.Members.Adding;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Groups.Members.for_AddGroupMember;

public class when_the_workspace_is_deleted_while_adding : Specification
{
    [Fact]
    public async Task should_not_recreate_the_private_file_after_cleanup_removed_it()
    {
        using var members = new PrivateMembersStore();
        await using var scenario = new CommandScenario<AddGroupMember>();
        members.ConfigureCommands(scenario.Services);
        var workspace = WorkspaceId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), false));
        members.Store.Add(workspace.Value, new GroupMemberId(Guid.NewGuid()), "Existing", DateTimeOffset.UnixEpoch);

        // Hold the lock as the deletion cleanup does, and let the command queue behind it.
        var cleanup = await members.Store.Lock(TestContext.Current.CancellationToken);
        var adding = scenario.Execute(new AddGroupMember(workspace, new(Guid.NewGuid()), "RacedLabel"), TestContext.Current.CancellationToken);
        // A deliberate wait: the command must have started and be blocked on the lock; there is no signal for that.
        await Task.Delay(200, TestContext.Current.CancellationToken);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceDeleted());
        members.Store.DeleteWorkspace(workspace.Value);
        cleanup.Dispose();

        var result = await adding;

        result.ShouldHaveExceptions();
        result.ExceptionMessages.ShouldEqual(["group-members.inactive-workspace"]);
        members.Store.Workspaces().ShouldNotContain(workspace.Value);
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
