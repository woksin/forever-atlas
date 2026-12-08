using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.DropAttempts.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Farming.DropAttempts.Backup.for_DropTargetsSection;

public class when_restoring_drop_targets : Specification
{
    const string Suffix = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string Target = """{"id":"0c0c0c0c-0000-4000-8000-000000000001","itemId":19019,"name":"Thunderfury","basis":2,"definedAt":"2031-05-04T00:00:00+00:00","manualAttempts":[%ATTEMPTS%]}""";
    static readonly Guid Unknown = Guid.Parse("0c0c0c0c-0000-4000-8000-0000000000aa");

    static BackupSectionPlan Plan(string targets, Func<Guid, CharacterId?>? raw = null) => new DropTargetsSection(null!).Restore(
        JsonDocument.Parse(targets).RootElement,
        new BackupRestoreContext { Json = BackupJson.Options, Character = _ => null, Workspace = WorkspaceId.New(), RawCharacter = raw ?? (_ => null) });

    static string Attempts(string rows) => Target.Replace("%ATTEMPTS%", rows);

    [Theory]
    [InlineData("""[{"id":"00000000-0000-0000-0000-000000000000","name":"x","manualAttempts":[]}]""", "A drop target " + Suffix)]
    [InlineData("""[{"id":"0c0c0c0c-0000-4000-8000-000000000001","name":null,"manualAttempts":[]}]""", "A drop target " + Suffix)]
    [InlineData("""[{"id":"0c0c0c0c-0000-4000-8000-000000000001","name":"x","manualAttempts":null}]""", "A drop target " + Suffix)]
    public void should_refuse_a_malformed_target_with_the_legacy_text(string targets, string refusal) => Plan(targets).Refusal.ShouldEqual(refusal);

    [Fact]
    public void should_refuse_a_target_that_repeats_an_id() =>
        Plan("[" + Attempts("") + "," + Attempts("") + "]").Refusal.ShouldEqual("A drop target " + Suffix);

    [Fact]
    public void should_report_one_summary_row_per_target_not_per_event() =>
        Plan("[" + Attempts("") + "]").Summaries!.ShouldContainOnly(new BackupSectionSummary("dropTargets", 1, 0));

    [Fact]
    public void should_report_no_row_for_an_empty_array() => Plan("[]").Summaries!.ShouldBeEmpty();

    [Fact]
    public void should_warn_once_for_each_attempt_of_a_character_the_file_does_not_identify() =>
        Plan("[" + Attempts($$"""{"characterId":"{{Unknown}}","at":"2031-05-04T00:00:00+00:00","count":2}""") + "]")
            .Warnings["dropAttemptCharacterNotFound"].ShouldEqual(1);
}
