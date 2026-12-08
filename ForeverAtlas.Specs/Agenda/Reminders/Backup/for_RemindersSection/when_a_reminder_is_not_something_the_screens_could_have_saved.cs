using System.Text.Json;
using ForeverAtlas.Agenda.Reminders.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Agenda.Reminders.Backup.for_RemindersSection;

public class when_a_reminder_is_not_something_the_screens_could_have_saved : Specification
{
    const string Suffix = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string Reminder = """{"id":"0c0c0c0c-0000-4000-8000-000000000001","text":"Renew","dueAt":"2031-05-05T00:00:00+00:00","createdAt":"2031-05-04T00:00:00+00:00"}""";

    static string? Refusal(string reminders) => new RemindersSection(null!).Restore(JsonDocument.Parse(reminders).RootElement,
        new BackupRestoreContext { Character = _ => null, Workspace = WorkspaceId.New() }).Refusal;

    [Theory]
    [InlineData("[null]")]
    [InlineData("""[{"id":"00000000-0000-0000-0000-000000000000","text":"Renew","dueAt":"2031-05-05T00:00:00+00:00","createdAt":"2031-05-04T00:00:00+00:00"}]""")]
    [InlineData("""[{"id":"0c0c0c0c-0000-4000-8000-000000000001","text":"Renew","dueAt":"2031-05-05T00:00:00+00:00"}]""")]
    [InlineData("[" + Reminder + "," + Reminder + "]")]
    public void should_refuse_the_reminder_with_the_legacy_text(string reminders) => Refusal(reminders).ShouldEqual("A reminder " + Suffix);

    [Fact]
    public void should_quote_the_text_of_a_reminder_the_command_would_refuse() =>
        Refusal("""[{"id":"0c0c0c0c-0000-4000-8000-000000000001","text":"","dueAt":"2031-05-05T00:00:00+00:00","createdAt":"2031-05-04T00:00:00+00:00"}]""")
            .ShouldEqual("The reminder \"\" " + Suffix);
}
