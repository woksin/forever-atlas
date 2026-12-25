using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives;
using ForeverAtlas.Groups.SupplyDrives.Needs.Adding;
using ForeverAtlas.Groups.SupplyDrives.Needs.Removing;
using ForeverAtlas.Groups.SupplyDrives.Promises.Recording;
using ForeverAtlas.Groups.SupplyDrives.Promises.Withdrawing;
using ForeverAtlas.Groups.SupplyDrives.Starting;
using ForeverAtlas.Specs.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Groups.SupplyDrives.for_RemoveSupplyNeed;

public class when_a_line_is_in_use : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_remove_the_line_only_after_the_promise_is_withdrawn(bool withdrawn)
    {
        using var members = new PrivateMembersStore();
        await using var scenario = new CommandScenario<RemoveSupplyNeed>();
        members.ConfigureCommands(scenario.Services);
        var workspace = WorkspaceId.New();
        var drive = new SupplyDriveId(Guid.NewGuid());
        var need = new SupplyNeedId(Guid.NewGuid());
        var promise = new SupplyEntryId(Guid.NewGuid());
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false), new SupplyDriveStarted(workspace, drive, "Flasks", "2027-01-08"),
            new SupplyNeedAdded(workspace, drive, need, 13510, 40), new SupplyPromised(workspace, drive, need, promise, new GroupMemberId(Guid.NewGuid()), 20));
        if (withdrawn) scenario.Given.ForEventSource(workspace).Events(new SupplyPromiseWithdrawn(workspace, drive, promise));

        var result = await scenario.Execute(new(workspace, drive, need), TestContext.Current.CancellationToken);

        if (withdrawn)
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<RemoveSupplyNeed, SupplyNeedRemoved>(workspace, fact => fact.NeedId == need && fact.DriveId == drive);
            return;
        }

        result.ValidationResults.ShouldContain(validation => validation.Reason == ValidationResultReason.Rule &&
            validation.Members.Contains(nameof(RemoveSupplyNeed.NeedId), StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
