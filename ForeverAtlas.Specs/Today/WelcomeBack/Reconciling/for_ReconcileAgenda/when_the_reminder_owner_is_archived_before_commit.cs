using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Today.WelcomeBack.Reconciling;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Today.WelcomeBack.Reconciling.for_ReconcileAgenda;

public class when_the_reminder_owner_is_archived_before_commit : Specification
{
    static readonly DateTimeOffset _due = DateTimeOffset.UnixEpoch;
    readonly CommandScenario<ReconcileAgenda> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly ReminderId _reminder = ReminderId.New();
    readonly CharacterId _owner = CharacterId.New();
    CommandResult _result = null!;

    void Establish()
    {
        _scenario.Services.AddSingleton(TimeProvider.System);
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false));
        _scenario.Given.ForEventSource(_owner).Events(new CharacterObserved(
            _workspace, ImportBatchId.For(_workspace, "initial"), "account", "alt", "Alt", null, null, 60, null, "eu", "forever", _due, false));
        _scenario.Given.ForEventSource(_reminder).Events(new ReminderCreated(_workspace, _owner, "Restock", _due));
        _scenario.AppendConcurrently(_owner, new CharacterArchived(_workspace));
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, [new(_reminder.Value, _due, null)], null, null));

    [Fact]
    public void should_refuse_the_stale_owner_read() => _result.ValidationResults.ShouldContain(error =>
        error.Reason == ValidationResultReason.ConcurrencyViolation && error.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_append_neither_the_reminder_completion_nor_the_group_marker() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
