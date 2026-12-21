using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Council;
using ForeverAtlas.Specs.Groups.Council.for_ImportCouncilProfile;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.Members.Forgetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Erasure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Groups.Members.for_ForgetGroupMember;

public class when_forgetting_a_member : Specification
{
    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public async Task should_forget_only_that_member_and_their_profile_and_record_a_label_free_fact(bool sameOrigin, bool known, bool retiredBeforeCommit)
    {
        using var members = new PrivateMembersStore();
        using var council = new CouncilTestDirectory();
        await using var scenario = new CommandScenario<ForgetGroupMember>();
        scenario.Services.AddSingleton(council.Store);
        var now = new DateTimeOffset(2026, 1, 31, 12, 0, 0, TimeSpan.Zero);
        scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(now));
        members.ConfigureCommands(scenario.Services, sameOrigin);
        var workspace = WorkspaceId.New();
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Fixture"), false));
        if (retiredBeforeCommit) scenario.AppendConcurrently(workspace, new WorkspaceSourceRetired(workspace, Guid.NewGuid()));
        var target = new GroupMemberId(Guid.NewGuid());
        var other = new GroupMemberId(Guid.NewGuid());
        var profile = new StoredProfile(target, now.ToUnixTimeSeconds(), new(2026, 2, 14), true, "Private profile");
        if (known)
        {
            members.Store.Add(workspace.Value, target, "PrivateTankLabel", now);
            council.Store.Save(workspace.Value, profile);
        }
        members.Store.Add(workspace.Value, other, "Other", now);
        var otherProfile = profile with { MemberId = other, Contents = "Other profile" };
        council.Store.Save(workspace.Value, otherProfile);

        var result = await scenario.Execute(new ForgetGroupMember(workspace, target), TestContext.Current.CancellationToken);

        var remaining = members.Store.Read(workspace.Value);
        if (!sameOrigin || retiredBeforeCommit)
        {
            if (!sameOrigin) Assert.False(result.IsAuthorized);
            else result.ValidationResults.ShouldContain(validation => validation.Reason == ValidationResultReason.ConcurrencyViolation);
            await scenario.ShouldNotHaveAppendedEvents();
            council.Store.Read(workspace.Value, target).Single().ShouldEqual(profile);
            return;
        }

        result.ShouldBeSuccessful();
        council.Store.Read(workspace.Value).Single().ShouldEqual(otherProfile);
        remaining.Select(row => row.Id).Order().ShouldEqual(new[] { target, other }.Where(id => known || id == other).Order());
        if (!known)
        {
            await scenario.ShouldNotHaveAppendedEvents();
            return;
        }

        await scenario.ShouldHaveAppendedEvent<ForgetGroupMember, GroupMemberForgotten>(workspace, fact => fact.MemberId == target);
        var log = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace);
        System.Text.Json.JsonSerializer.Serialize(log.Select(entry => entry.Content)).ShouldNotContain("PrivateTankLabel");

        // The reactor deletes the row from the recorded fact; delivering it twice is harmless.
        var cleanup = new GroupMembersCleanup(members.Store);
        var forgotten = new GroupMemberForgotten(target, now);
        await cleanup.Forgotten(forgotten, EventContext.EmptyWithEventSourceId(workspace));
        await cleanup.Forgotten(forgotten, EventContext.EmptyWithEventSourceId(workspace));
        members.Store.Read(workspace.Value).Select(row => row.Label).ShouldEqual(["Other"]);
        members.RawBytes(workspace.Value).ShouldNotContain("PrivateTankLabel");
    }
}
