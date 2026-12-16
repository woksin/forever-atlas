using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Agenda.RunRoster;
using ForeverAtlas.Agenda.RunRoster.AddingSlot;
using ForeverAtlas.Agenda.RunRoster.Listing;
using ForeverAtlas.Agenda.RunRoster.Planning;
using ForeverAtlas.Agenda.RunRoster.Removing;
using ForeverAtlas.Agenda.RunRoster.RemovingSlot;
using ForeverAtlas.Agenda.RunRoster.Revising;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Agenda.RunRoster.for_RunRoster;

public class when_changing_a_run_roster
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly RunSheetId _sheet = new(Guid.NewGuid());
    static readonly RunDetails Details = new(new(2026, 1, 1), new("Deadmines"), null);
    static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task should_plan_a_private_sheet_with_the_default_retention()
    {
        await using var scenario = Scenario<PlanRun>();
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false));
        var details = Details with { Instance = new("  Deadmines  "), Note = new("  Meet at the entrance  ") };

        var result = await scenario.Execute(new(_workspace, details), Token);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<PlanRun, RunPlanned>(_workspace, planned => planned.WorkspaceId == _workspace && planned.SheetId.Value != Guid.Empty &&
            planned.Details == new RunDetails(new(2026, 1, 1), new("Deadmines"), new("Meet at the entrance"), 30));
    }

    [Fact]
    public async Task should_add_a_slot_with_the_chosen_role_status_and_note()
    {
        await using var scenario = Scenario<AddRunSlot>();
        Seed(scenario);
        var details = new SlotDetails(RunRole.Damage, new("  Quill  "), RunSlotStatus.Backup, new("  Bring food  "));

        var result = await scenario.Execute(new(_workspace, _sheet, details), Token);

        result.ShouldBeSuccessful();
        await scenario.ShouldHaveAppendedEvent<AddRunSlot, RunSlotAdded>(_workspace, added => added.SheetId == _sheet &&
            added.SlotId.Value != Guid.Empty && added.Details == new SlotDetails(RunRole.Damage, new("Quill"), RunSlotStatus.Backup, new("Bring food")));
    }

    [Theory]
    [InlineData("removed", 2)]
    [InlineData("expired", 31)]
    [InlineData("other workspace", 2)]
    public async Task should_refuse_revision_of_a_sheet_not_retained_in_this_workspace(string state, int day)
    {
        await using var scenario = Scenario<ReviseRun>(day);
        if (state == "other workspace")
        {
            scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false));
            var other = WorkspaceId.New();
            scenario.Given.ForEventSource(other).Events(new WorkspaceCreated(new("Other"), false), new RunPlanned(other, _sheet, Details));
        }
        else if (state == "removed") Seed(scenario, new RunRemoved(_workspace, _sheet));
        else Seed(scenario);

        var result = await scenario.Execute(new(_workspace, _sheet, Details with { Date = new(2026, 2, 5) }), Token);

        result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.Rule &&
            rule.Members.Contains(nameof(ReviseRun.SheetId), StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public async Task should_refuse_a_retention_longer_than_a_year()
    {
        await using var scenario = Scenario<PlanRun>();
        scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Home"), false));

        var result = await scenario.Execute(new(_workspace, Details with { RetentionDays = RunRosterRules.MaximumRetentionDays + 1 }), Token);

        result.IsSuccess.ShouldBeFalse();
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public async Task should_refuse_removing_a_slot_not_on_that_sheet()
    {
        await using var scenario = Scenario<RemoveRunSlot>();
        Seed(scenario);

        var result = await scenario.Execute(new(_workspace, _sheet, new(Guid.NewGuid())), Token);

        result.ValidationResults.ShouldContain(rule => rule.Reason == ValidationResultReason.Rule &&
            rule.Members.Contains(nameof(RemoveRunSlot.SlotId), StringComparer.OrdinalIgnoreCase));
        await scenario.ShouldNotHaveAppendedEvents();
    }

    [Fact]
    public void should_refuse_to_add_more_slots_to_a_full_sheet()
    {
        var details = new SlotDetails(RunRole.Tank, new("Quill"), RunSlotStatus.Asked, null);
        var slots = Enumerable.Range(0, RunRosterRules.MaximumSlots).Select(_ => new RunSlot(new(Guid.NewGuid()), details)).ToArray();
        var book = new RunRosterBook(_workspace, [new(_sheet, Details, slots)]);
        var command = new AddRunSlot(_workspace, _sheet, details);

        var result = command.Handle(new WorkspaceContents(_workspace, false, [], []), book, Clock(2));

        (result.TryGetError(out var error) && error.Members.Contains(nameof(command.SheetId), StringComparer.OrdinalIgnoreCase)).ShouldBeTrue();
    }

    static CommandScenario<T> Scenario<T>(int day = 2) where T : class
    {
        var scenario = new CommandScenario<T>();
        scenario.Services.AddSingleton<TimeProvider>(Clock(day));
        return scenario;
    }

    static FakeTimeProvider Clock(int day) => new(new DateTimeOffset(2026, 1, day, 0, 0, 0, TimeSpan.Zero));

    void Seed<T>(CommandScenario<T> scenario, params object[] later) where T : class =>
        scenario.Given.ForEventSource(_workspace).Events([new WorkspaceCreated(new("Home"), false), new RunPlanned(_workspace, _sheet, Details), .. later]);
}
