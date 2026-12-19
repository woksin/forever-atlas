using Cratis.Chronicle.Events;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Notifications.AlertDelivery.Listing;
using ForeverAtlas.Notifications.AlertDelivery.Recording;
using ForeverAtlas.Notifications.AlertHistory.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Notifications.AlertDelivery.Recording.for_RecordAlertHeldBack;

public class when_recording_a_held_notification
{
    readonly WorkspaceContents _workspace = new(WorkspaceId.New(), false, [], []);

    [Theory]
    [InlineData("quiet-hours")]
    [InlineData("permission-blocked")]
    public async Task should_show_the_first_held_outcome_in_the_log_until_the_workspace_is_deleted(string reason)
    {
        using var scenario = new ReadModelScenario<AlertDeliveryLog>();
        var command = Command() with { Reason = new(reason) };
        var result = command.Handle(null, _workspace);
        result.TryGetResult(out var events).ShouldBeTrue();
        var facts = events!.ToArray();
        var held = facts.Select(fact => fact.Event).OfType<AlertHeldBack>().Single();
        var index = facts.Select(fact => fact.Event).OfType<WorkspaceAlertIndexed>().Single();
        var source = command.GetEventSourceId();
        index.AlertId.Value.ToString().ShouldEqual(source.Value);

        // A replayed duplicate cannot replace the initial occurrence or add a second entry.
        await scenario.ProcessAppendedEvents([At(source, held, 0), At(source, held with { At = held.At.AddHours(1) }, 1)]);
        var row = scenario.InstanceForEventSourceId(source)!;
        (row.WorkspaceId, row.Reason, row.At).ShouldEqual((_workspace.Id, reason, held.At));

        var duplicate = command.Handle(row, _workspace);
        duplicate.TryGetResult(out var duplicateEvents).ShouldBeTrue();
        duplicateEvents!.ShouldBeEmpty();

        await scenario.ProcessAppendedEvents([At(source, new AlertRemovedWithWorkspace(), 2)]);
        scenario.InstanceForEventSourceId(source).ShouldBeNull();
    }

    [Theory]
    [InlineData("agenda", "unknown")]
    [InlineData("unknown", "quiet-hours")]
    public void should_refuse_unknown_kinds_or_reasons(string kind, string reason)
    {
        var command = Command() with { Kind = new(kind), Reason = new(reason) };
        new RecordAlertHeldBackValidator().Validate(command).IsValid.ShouldBeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_refuse_a_foreign_character_even_if_the_alert_already_exists(bool duplicate)
    {
        var command = Command() with { CharacterId = CharacterId.New() };
        var existing = duplicate ? new AlertDeliveryLog(new(Guid.Parse(command.GetEventSourceId().Value)), _workspace.Id, command.Key,
            "agenda", "Reminder due", "Do the thing", "quiet-hours", command.At) : null;

        var result = command.Handle(existing, _workspace);
        (result.TryGetError(out var error) && error.Members.Contains(nameof(command.CharacterId), StringComparer.OrdinalIgnoreCase)).ShouldBeTrue();
    }

    [Fact]
    public void should_use_the_occurrence_local_day_to_identify_retries()
    {
        var command = Command() with { LocalOffsetMinutes = 120 };
        var sources = new[] { command, command with { At = command.At.AddHours(1) }, command with { At = command.At.AddHours(2) } }
            .Select(attempt => attempt.GetEventSourceId().Value).ToArray();

        var otherKind = command with { Kind = new("undercuts") };
        (sources[0] == sources[1] && sources[0] != sources[2] && sources[0] != otherKind.GetEventSourceId().Value).ShouldBeTrue();
    }

    RecordAlertHeldBack Command() => new(_workspace.Id, new("reminder:example"), new("agenda"), new("quiet-hours"), new("Reminder due"),
        new("Do the thing"), null, new(2026, 12, 7, 20, 0, 0, TimeSpan.Zero), 0);

    static AppendedEvent At(EventSourceId source, object fact, ulong sequence) => new(EventContext.EmptyWithEventSourceId(source) with
    {
        EventType = Defaults.Instance.EventTypes.GetEventTypeFor(fact.GetType()), SequenceNumber = sequence
    }, fact);
}
