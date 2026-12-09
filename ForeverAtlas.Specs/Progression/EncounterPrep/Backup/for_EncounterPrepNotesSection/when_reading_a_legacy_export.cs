using System.Text.Json;
using ForeverAtlas.Progression.EncounterPrep.Backup;
using ForeverAtlas.Progression.EncounterPrep.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Progression.EncounterPrep.Backup.for_EncounterPrepNotesSection;

public class when_reading_a_legacy_export : Specification
{
    const string Note = """{"key":{"instance":"Karazhan","boss":"Moroes","build":"Tank"},"text":"  Kill the adds. "}""";
    const string Shouted = """{"key":{"instance":" KARAZHAN","boss":"moroes","build":"tank"},"text":"Again"}""";
    readonly WorkspaceId _workspace = WorkspaceId.New();
    EncounterPrepNotesSection _section = null!;

    void Establish() => _section = new(null!);

    BackupSectionPlan Restore(string json) => _section.Restore(JsonDocument.Parse(json).RootElement, BackupRestoreContext.FromResolver(_workspace, _ => null));

    [Fact] public void should_save_the_trimmed_note() =>
        ((EncounterPrepNoteSaved)Restore($"[{Note}]").Events.Single().Event).Note.Text.ShouldEqual("Kill the adds.");

    [Fact] public void should_report_one_summary_row() =>
        Restore($"[{Note}]").Summaries!.Single().ShouldEqual(new BackupSectionSummary("encounterPrepNotes", 1, 0));

    [Fact] public void should_report_nothing_for_an_empty_array() => Restore("[]").Summaries!.ShouldBeEmpty();

    [Fact] public void should_refuse_the_same_encounter_written_twice() =>
        Restore($"[{Note},{Shouted}]").Refusal.ShouldEqual("The encounter prep notes section is not something Forever Atlas would have exported, so nothing was imported.");
}
