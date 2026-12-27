using System.Text.Json;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives;
using ForeverAtlas.Groups.SupplyDrives.Closing;
using ForeverAtlas.Groups.SupplyDrives.HandIns.Recording;
using ForeverAtlas.Groups.SupplyDrives.HandIns.Voiding;
using ForeverAtlas.Groups.SupplyDrives.Listing;
using ForeverAtlas.Groups.SupplyDrives.Needs.Adding;
using ForeverAtlas.Groups.SupplyDrives.Starting;
using ForeverAtlas.Specs.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Groups.SupplyDrives.for_HandInSupply;

public class when_recording_a_hand_in : Specification
{
    public enum Case { Fresh, Repeated, RepeatedAfterClosing, RepeatedAfterVoiding, OtherAmount, UnknownMember, ForgottenMember, Demo, Closed, ClosedBeforeCommit }

    static readonly DateTimeOffset _now = new(2027, 1, 8, 20, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(Case.Fresh, null)]
    [InlineData(Case.Repeated, null)]
    [InlineData(Case.RepeatedAfterClosing, null)]
    [InlineData(Case.RepeatedAfterVoiding, null)]
    [InlineData(Case.OtherAmount, nameof(HandInSupply.EntryId))]
    [InlineData(Case.UnknownMember, nameof(HandInSupply.MemberId))]
    [InlineData(Case.ForgottenMember, nameof(HandInSupply.MemberId))]
    [InlineData(Case.Demo, nameof(HandInSupply.WorkspaceId))]
    [InlineData(Case.Closed, nameof(HandInSupply.DriveId))]
    [InlineData(Case.ClosedBeforeCommit, null)]
    public async Task should_record_each_hand_in_once_and_only_on_an_open_drive(Case handIn, string? refusedMember)
    {
        using var members = new PrivateMembersStore();
        await using var scenario = new CommandScenario<HandInSupply>();
        members.ConfigureCommands(scenario.Services);
        var workspace = WorkspaceId.New();
        var member = new GroupMemberId(Guid.NewGuid());
        members.Store.Add(handIn == Case.UnknownMember ? Guid.NewGuid() : workspace.Value, member, "Private member label", DateTimeOffset.UnixEpoch);
        if (handIn == Case.ForgottenMember) members.Store.Retire(workspace.Value, [member], _now);
        scenario.Services.AddSingleton<TimeProvider>(new FakeTimeProvider(_now));
        var command = new HandInSupply(workspace, new(Guid.NewGuid()), new(Guid.NewGuid()), new(Guid.NewGuid()), member, 8);
        var given = scenario.Given.ForEventSource(workspace);
        given.Events(new WorkspaceCreated(new("Home"), handIn == Case.Demo), new SupplyDriveStarted(workspace, command.DriveId, "Flasks", "2027-01-08"),
            new SupplyNeedAdded(workspace, command.DriveId, command.NeedId, 13510, 40));
        if (handIn is Case.Repeated or Case.RepeatedAfterClosing or Case.RepeatedAfterVoiding or Case.OtherAmount)
            given.Events(new SupplyHandedIn(workspace, command.DriveId, command.NeedId, command.EntryId, member, handIn == Case.OtherAmount ? 9 : 8));
        if (handIn == Case.RepeatedAfterVoiding) given.Events(new SupplyHandInVoided(workspace, command.DriveId, command.EntryId));
        var closed = new SupplyDriveClosed(workspace, command.DriveId);
        if (handIn is Case.Closed or Case.RepeatedAfterClosing) given.Events(closed);
        if (handIn == Case.ClosedBeforeCommit) scenario.AppendConcurrently(workspace, closed);

        var result = await scenario.Execute(command, TestContext.Current.CancellationToken);

        if (handIn == Case.Fresh)
        {
            result.ShouldBeSuccessful();
            await scenario.ShouldHaveAppendedEvent<HandInSupply, SupplyHandedIn>(workspace, fact =>
                fact.EntryId == command.EntryId && fact.NeedId == command.NeedId && fact.MemberId == member && fact.Amount == 8);
            var log = await scenario.EventLog.GetFromSequenceNumber(EventSequenceNumber.First, workspace);
            JsonSerializer.Serialize(log.Select(row => row.Content)).ShouldNotContain("Private member label");
            members.Store.Read(workspace.Value).Single().LastUsedAt.ShouldEqual(_now.ToUnixTimeSeconds());
            return;
        }

        if (handIn == Case.ClosedBeforeCommit)
        {
            result.ValidationResults.ShouldContain(validation =>
                validation.Reason == ValidationResultReason.ConcurrencyViolation && validation.ReasonDetail == "ReadChanged");
        }
        else if (refusedMember is null)
        {
            result.ShouldBeSuccessful();
        }
        else
        {
            result.ValidationResults.ShouldContain(validation => validation.Reason == ValidationResultReason.Rule &&
                validation.Members.Contains(refusedMember, StringComparer.OrdinalIgnoreCase));
        }

        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public void should_not_count_a_repeated_fact_again_after_voiding()
    {
        var workspace = WorkspaceId.New();
        var handedIn = new SupplyHandedIn(workspace, new(Guid.NewGuid()), new(Guid.NewGuid()), new(Guid.NewGuid()), new(Guid.NewGuid()), 8);
        var book = SupplyDriveBook.Reduce(new SupplyDriveStarted(workspace, handedIn.DriveId, "Flasks", "2027-01-08"), null);
        var voided = SupplyDriveBook.Reduce(new SupplyHandInVoided(workspace, handedIn.DriveId, handedIn.EntryId), SupplyDriveBook.Reduce(handedIn, book));

        var repeated = SupplyDriveBook.Reduce(handedIn, voided);

        repeated!.Drives.Single().Entries.Select(entry => entry.Withdrawn).ShouldEqual([true]);
    }
}
