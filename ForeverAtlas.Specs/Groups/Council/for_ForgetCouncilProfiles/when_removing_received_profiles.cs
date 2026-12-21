using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Council;
using ForeverAtlas.Groups.Council.Forgetting;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Specs.Groups.Council.for_ImportCouncilProfile;
using ForeverAtlas.Specs.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Groups.Council.for_ForgetCouncilProfiles;

public class when_removing_received_profiles : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_remove_only_the_selected_profiles_and_emit_the_count(bool all)
    {
        using var members = new PrivateMembersStore();
        using var directory = new CouncilTestDirectory();
        await using var scenario = new CommandScenario<ForgetCouncilProfiles>();
        members.ConfigureCommands(scenario.Services);
        scenario.Services.AddSingleton(directory.Store);
        var workspace = WorkspaceId.New();
        var other = WorkspaceId.New();
        var first = new GroupMemberId(Guid.NewGuid());
        var second = new GroupMemberId(Guid.NewGuid());
        var valid = new DateOnly(2026, 12, 1);
        directory.Store.Save(workspace.Value, new(first, 0, valid, false, "first"), new(second, 0, valid, false, "second"));
        directory.Store.Save(other.Value, new StoredProfile(first, 0, valid, false, "other"));
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false));

        var result = await scenario.Execute(new(workspace, all ? null : first, all), TestContext.Current.CancellationToken);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<ForgetCouncilProfiles, CouncilProfilesForgotten>(workspace,
            fact => fact.WorkspaceId == workspace && fact.Count == (all ? 2 : 1));
        if (all) directory.Store.Read(workspace.Value).ShouldBeEmpty();
        else directory.Store.Read(workspace.Value).Single().MemberId.ShouldEqual(second);
        directory.Store.Read(other.Value).Single().Contents.ShouldEqual("other");
    }

    [Fact]
    public async Task should_remove_that_workspaces_profiles_when_the_workspace_is_deleted()
    {
        using var members = new PrivateMembersStore();
        using var directory = new CouncilTestDirectory();
        var deleted = WorkspaceId.New();
        var kept = WorkspaceId.New();
        var row = new StoredProfile(new(Guid.NewGuid()), 0, new(2026, 12, 1), false, "profile");
        directory.Store.Save(deleted.Value, row);
        directory.Store.Save(kept.Value, row);

        await new CouncilProfileCleanup(members.Store, directory.Store).Deleted(new WorkspaceDeleted(), EventContext.EmptyWithEventSourceId(deleted));

        directory.Store.Read(deleted.Value).ShouldBeEmpty();
        directory.Store.Read(kept.Value).Single().ShouldEqual(row);
    }
}
