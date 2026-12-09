using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.DropAttempts.Backup;
using ForeverAtlas.Farming.DropAttempts.RecordingAttempts;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Farming.DropAttempts.Backup.for_DropTargetsSection;

// Migrated from the central import plan specs (when_the_file_contradicts_itself, when_attempts_of_unidentified_characters_share_a_day).
public class when_manual_attempts_contradict_themselves : Specification
{
    static readonly Guid Banker = Guid.Parse("0b0b0b0b-0000-4000-8000-000000000001");
    static readonly Guid Stranger = Guid.Parse("0b0b0b0b-0000-4000-8000-000000000002");
    static readonly CharacterId BankerCharacter = new(Guid.NewGuid());

    static BackupSectionPlan Plan(string rows) => new DropTargetsSection(null!).Restore(
        JsonDocument.Parse($$"""[{"id":"0c0c0c0c-0000-4000-8000-000000000001","itemId":19019,"name":"Thunderfury","basis":2,"definedAt":"2031-05-04T00:00:00+00:00","manualAttempts":[{{rows}}]}]""").RootElement,
        new BackupRestoreContext { Json = BackupJson.Options, Character = _ => null, Workspace = WorkspaceId.New(), RawCharacter = id => id == Banker ? BankerCharacter : null });

    static string Row(Guid character, string at, int count) => $$"""{"characterId":"{{character}}","at":"{{at}}","count":{{count}}}""";

    [Theory]
    [InlineData("a correction that removes more than its own character counted, hidden by another character's count", "ROWS_BORROW")]
    [InlineData("a correction dated before the attempts it corrects", "ROWS_EARLY")]
    [InlineData("one day of attempts that adds up to more than a target can hold", "ROWS_HUGE")]
    public void should_refuse_the_target(string _, string shape)
    {
        var rows = shape switch
        {
            "ROWS_BORROW" => Row(Banker, "2031-05-02T00:00:00+00:00", -3) + "," + """{"characterId":null,"at":"2031-05-02T00:00:00+00:00","count":10}""",
            "ROWS_EARLY" => Row(Banker, "2031-05-01T00:00:00+00:00", -3) + "," + Row(Banker, "2031-05-02T00:00:00+00:00", 10),
            _ => string.Join(",", Enumerable.Range(0, 3).Select(hour => Row(Banker, $"2031-05-02T0{hour}:00:00+00:00", int.MaxValue / 2)))
        };

        Plan(rows).Refusal.ShouldNotBeNull();
    }

    [Fact]
    public void should_record_the_attempts_of_characters_the_file_does_not_identify_once_for_nobody() =>
        Plan(Row(Stranger, "2031-05-02T00:00:00+00:00", 2) + "," + Row(Guid.NewGuid(), "2031-05-02T01:00:00+00:00", 5))
            .Events.Select(entry => entry.Event).OfType<DropAttemptsRecorded>().ShouldContainOnly(new DropAttemptsRecorded(null, 7));
}
