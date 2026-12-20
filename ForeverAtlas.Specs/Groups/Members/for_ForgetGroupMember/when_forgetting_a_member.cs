using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.Members.Forgetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Groups.Members.for_ForgetGroupMember;

public class when_forgetting_a_member : Specification
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task should_forget_only_that_member_and_record_a_label_free_fact(bool sameOrigin, bool known)
    {
        using var members = new PrivateMembersStore();
        await using var scenario = new CommandScenario<ForgetGroupMember>();
        var now = new DateTimeOffset(2026, 1, 31, 12, 0, 0, TimeSpan.Zero);
        scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(now));
        members.ConfigureCommands(scenario.Services, sameOrigin);
        var workspace = WorkspaceId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), false));
        var target = new GroupMemberId(Guid.NewGuid());
        var other = new GroupMemberId(Guid.NewGuid());
        if (known) members.Store.Add(workspace.Value, target, "PrivateTankLabel", now);
        members.Store.Add(workspace.Value, other, "Other", now);

        var result = await scenario.Execute(new ForgetGroupMember(workspace, target), TestContext.Current.CancellationToken);

        var remaining = members.Store.Read(workspace.Value);
        if (!sameOrigin)
        {
            Assert.False(result.IsAuthorized);
            await scenario.ShouldNotHaveAppendedEvents();
            return;
        }

        result.ShouldBeSuccessful();
        remaining.Select(row => row.Label).ShouldEqual(["Other"]);
        if (!known)
        {
            await scenario.ShouldNotHaveAppendedEvents();
            return;
        }

        await scenario.ShouldHaveAppendedEvent<ForgetGroupMember, GroupMemberForgotten>(workspace, fact => fact.MemberId == target);
        // The recorded fact needs no retry once Chronicle has it.
        members.Store.Pending(workspace.Value).ShouldBeEmpty();
        var log = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace);
        System.Text.Json.JsonSerializer.Serialize(log.Select(entry => entry.Content)).ShouldNotContain("PrivateTankLabel");
    }
}
