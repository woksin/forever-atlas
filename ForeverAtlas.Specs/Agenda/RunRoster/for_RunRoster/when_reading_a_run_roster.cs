using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing.EventSequences;
using ForeverAtlas.Agenda.RunRoster;
using ForeverAtlas.Agenda.RunRoster.AddingSlot;
using ForeverAtlas.Agenda.RunRoster.Listing;
using ForeverAtlas.Agenda.RunRoster.Planning;
using ForeverAtlas.Agenda.RunRoster.Removing;
using ForeverAtlas.Agenda.RunRoster.RemovingSlot;
using ForeverAtlas.Agenda.RunRoster.Revising;
using ForeverAtlas.Agenda.RunRoster.RevisingSlot;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Time.Testing;
using Roster = ForeverAtlas.Agenda.RunRoster.Listing.RunRoster;

namespace ForeverAtlas.Specs.Agenda.RunRoster.for_RunRoster;

public class when_reading_a_run_roster
{
    [Fact]
    public async Task should_show_only_the_remaining_run_and_revised_slot()
    {
        using var scenario = new EventScenario();
        var workspace = WorkspaceId.New();
        var sheet = new RunSheetId(Guid.NewGuid());
        var removedSheet = new RunSheetId(Guid.NewGuid());
        var slot = new RunSlotId(Guid.NewGuid());
        var removedSlot = new RunSlotId(Guid.NewGuid());
        var run = new RunDetails(new(2026, 1, 4), new("Deadmines"), null);
        var revisedRun = new RunDetails(new(2026, 1, 5), new("Dire Maul"), new("Meet at the entrance"), 15);
        var asked = new SlotDetails(RunRole.Healer, new("Quill"), RunSlotStatus.Asked, null);
        var confirmed = new SlotDetails(RunRole.Tank, new("Reed"), RunSlotStatus.Confirmed, new("Bring repair supplies"));
        await scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false),
            new RunPlanned(workspace, sheet, run), new RunPlanned(workspace, removedSheet, run), new RunRevised(workspace, sheet, revisedRun),
            new RunSlotAdded(workspace, sheet, slot, asked), new RunSlotAdded(workspace, sheet, removedSlot, asked),
            new RunSlotRevised(workspace, sheet, slot, confirmed), new RunSlotRemoved(workspace, sheet, removedSlot), new RunRemoved(workspace, removedSheet));

        var roster = await Roster.RunRosterInWorkspace(workspace, "UTC", scenario.ReadModels, new FakeTimeProvider(At(2)));

        var remaining = roster.Upcoming.Single();
        remaining.Id.ShouldEqual(sheet);
        remaining.Details.ShouldEqual(revisedRun);
        remaining.Slots.Single().ShouldEqual(new RunSlot(slot, confirmed));
        roster.Recent.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(null, 30)]
    [InlineData(5, 5)]
    public async Task should_hide_the_sheet_at_its_retention_boundary_and_not_revive_it_on_replay(int? chosenDays, int cutoff)
    {
        using var scenario = new EventScenario();
        var workspace = WorkspaceId.New();
        var sheet = new RunSheetId(Guid.NewGuid());
        var details = new RunDetails(new(2026, 1, 1), new("Deadmines"), null);
        if (chosenDays is { } days) details = details with { RetentionDays = days };
        await scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false), new RunPlanned(workspace, sheet, details));
        var clock = new FakeTimeProvider(At(1).AddDays(cutoff - 1));
        var retained = await Roster.RunRosterInWorkspace(workspace, "UTC", scenario.ReadModels, clock);
        var book = await scenario.ReadModels.GetInstanceById<RunRosterBook>(workspace.Value);

        clock.Advance(TimeSpan.FromDays(1));
        var expired = await Roster.RunRosterInWorkspace(workspace, "UTC", scenario.ReadModels, clock);
        var lateRevision = new RunRevised(workspace, sheet, details with { Date = new(2026, 3, 1) });
        var replayed = RunRosterBook.Reduce(lateRevision, book, EventContext.EmptyWithEventSourceId(workspace) with { Occurred = clock.GetUtcNow() });

        retained.Recent.Single().Id.ShouldEqual(sheet);
        expired.Recent.ShouldBeEmpty();
        expired.Upcoming.ShouldBeEmpty();
        replayed!.Sheets.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("UTC", false)]
    [InlineData("America/Los_Angeles", true)]
    public async Task should_split_upcoming_and_recent_by_the_players_calendar_day(string timeZoneId, bool upcoming)
    {
        using var scenario = new EventScenario();
        var workspace = WorkspaceId.New();
        var sheet = new RunSheetId(Guid.NewGuid());
        await scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Home"), false),
            new RunPlanned(workspace, sheet, new RunDetails(new(2026, 1, 4), new("Deadmines"), null)));

        var roster = await Roster.RunRosterInWorkspace(workspace, timeZoneId, scenario.ReadModels, new FakeTimeProvider(At(5).AddHours(3)));

        (upcoming ? roster.Upcoming : roster.Recent).Single().Id.ShouldEqual(sheet);
    }

    static DateTimeOffset At(int day) => new(2026, 1, day, 0, 0, 0, TimeSpan.Zero);
}
