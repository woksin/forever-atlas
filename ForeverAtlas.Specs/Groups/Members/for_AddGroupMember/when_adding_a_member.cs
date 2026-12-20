using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.Members.Adding;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Groups.Members.for_AddGroupMember;

public class when_adding_a_member : Specification
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task should_keep_the_label_private_and_refuse_demo_and_retired_workspaces(bool isDemo, bool retired)
    {
        using var members = new PrivateMembersStore();
        await using var scenario = new CommandScenario<AddGroupMember>();
        members.ConfigureCommands(scenario.Services);
        var workspace = WorkspaceId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), isDemo));
        if (retired) scenario.Given.ForEventSource(workspace).Events(new WorkspaceDeleted());
        var id = new GroupMemberId(Guid.NewGuid());

        var result = await scenario.Execute(new AddGroupMember(workspace, id, " PrivateTankLabel "), TestContext.Current.CancellationToken);

        await scenario.ShouldNotHaveAppendedEvents();
        if (isDemo || retired)
        {
            members.Store.Read(workspace.Value).ShouldBeEmpty();
            return;
        }

        result.ShouldBeSuccessful();
        var row = Assert.Single(members.Store.Read(workspace.Value));
        row.Id.ShouldEqual(id);
        row.Label.ShouldEqual("PrivateTankLabel");
        // The label is not a Chronicle fact and is not copied into the command's causation.
        var log = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace);
        System.Text.Json.JsonSerializer.Serialize(log).ShouldNotContain("PrivateTankLabel");
    }
}
