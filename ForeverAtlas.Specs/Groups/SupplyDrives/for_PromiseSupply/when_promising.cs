using System.Text.Json;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives.Needs.Adding;
using ForeverAtlas.Groups.SupplyDrives.Promises.Recording;
using ForeverAtlas.Groups.SupplyDrives.Starting;
using ForeverAtlas.Specs.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Groups.SupplyDrives.for_PromiseSupply;

public class when_promising : Specification
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_record_a_promise_from_a_known_member_only(bool known)
    {
        using var members = new PrivateMembersStore();
        await using var scenario = new CommandScenario<PromiseSupply>();
        members.ConfigureCommands(scenario.Services);
        var workspace = WorkspaceId.New();
        var member = new GroupMemberId(Guid.NewGuid());
        members.Store.Add(known ? workspace.Value : Guid.NewGuid(), member, "Private member label", DateTimeOffset.UnixEpoch);
        var command = new PromiseSupply(workspace, new(Guid.NewGuid()), new(Guid.NewGuid()), new(Guid.NewGuid()), member, 8);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false),
            new SupplyDriveStarted(workspace, command.DriveId, "Flasks", "2027-01-08"),
            new SupplyNeedAdded(workspace, command.DriveId, command.NeedId, 13510, 40));

        var result = await scenario.Execute(command, TestContext.Current.CancellationToken);

        if (!known)
        {
            result.ValidationResults.ShouldContain(validation => validation.Members.Contains(nameof(PromiseSupply.MemberId), StringComparer.OrdinalIgnoreCase));
            await scenario.ShouldNotHaveAppendedEvents();
            return;
        }

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<PromiseSupply, SupplyPromised>(workspace, fact =>
            fact.EntryId == command.EntryId && fact.NeedId == command.NeedId && fact.MemberId == member && fact.Amount == 8);
        var log = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace);
        JsonSerializer.Serialize(log.Select(row => row.Content)).ShouldNotContain("Private member label");
    }
}
