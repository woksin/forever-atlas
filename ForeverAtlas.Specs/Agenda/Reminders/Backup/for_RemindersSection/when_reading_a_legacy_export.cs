using System.Text.Json;
using ForeverAtlas.Agenda.Reminders.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Agenda.Reminders.Backup.for_RemindersSection;

public class when_reading_a_legacy_export : Specification
{
    static readonly Guid Placed = new("0c0c0c0c-0000-4000-8000-000000000001");
    static readonly Guid Unplaced = new("0c0c0c0c-0000-4000-8000-000000000002");
    readonly RemindersSection _section = new(null!);
    JsonElement _value;
    BackupEntry[] _preview = [];
    BackupSectionPlan _restore = null!;

    void Establish() => _value = JsonDocument.Parse($$"""
        [{"id":"{{Placed:D}}","characterId":null,"text":"Renew  Flask","dueAt":"2031-05-05T00:00:00+00:00","createdAt":"2031-05-04T00:00:00+00:00","snoozedUntil":"2031-05-06T00:00:00+00:00"},
         {"id":"{{Unplaced:D}}","characterId":"0c0c0c0c-0000-4000-8000-0000000000ff","text":"Mail gold","dueAt":"2031-05-05T00:00:00+00:00","createdAt":"2031-05-04T00:00:00+00:00","snoozedUntil":null}]
        """).RootElement;

    void Because()
    {
        _preview = _section.Preview(_value, BackupPreviewSide.Empty);
        _restore = _section.Restore(_value, new BackupRestoreContext { Workspace = WorkspaceId.New(), Character = _ => null });
    }

    [Fact]
    public void should_create_and_snooze_the_reminder_that_needs_no_owner() =>
        _restore.Events.Select(entry => entry.Event.GetType().Name).ShouldEqualInOrder("ReminderCreated", "ReminderSnoozed");

    [Fact]
    public void should_report_reminders_not_events_with_the_skipped_one() =>
        _restore.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqualInOrder(("reminders", 1, 1));

    [Fact]
    public void should_warn_once_for_the_reminder_whose_owner_cannot_be_placed() =>
        _restore.Warnings.ShouldEqual(new Dictionary<string, int> { [WorkspaceImportWarnings.ReminderCharacterNotFound] = 1 });

    [Fact]
    public void should_key_the_preview_by_normalised_text() =>
        _preview.Select(row => row.Key).ShouldEqualInOrder("[\"RENEW FLASK\",null]", "[\"MAIL GOLD\",null]");
}
