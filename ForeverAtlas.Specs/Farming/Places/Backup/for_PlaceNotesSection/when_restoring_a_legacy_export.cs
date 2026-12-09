using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Farming.Places.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Farming.Places.Backup.for_PlaceNotesSection;

public class when_restoring_a_legacy_export : Specification
{
    static readonly Guid RestoredGoal = new("0b0b0b0b-0000-4000-8000-000000000001");
    static readonly Guid LeftOutGoal = new("0b0b0b0b-0000-4000-8000-000000000002");
    BackupSectionPlan _restore = null!;

    void Because()
    {
        var goals = JsonSerializer.SerializeToElement(new[] { RestoredGoal, LeftOutGoal }.Select(id => new { id }));
        var notes = JsonSerializer.SerializeToElement(new[]
        {
            Note(Guid.NewGuid(), null),
            Note(Guid.NewGuid(), RestoredGoal),
            Note(Guid.NewGuid(), LeftOutGoal)
        });
        _restore = new PlaceNotesSection(Substitute.For<IReadModels>()).Restore(notes, new BackupRestoreContext
        {
            Json = BackupJson.Options,
            Workspace = WorkspaceId.New(),
            Character = _ => null,
            Dependency = name => name == "accountGoals" ? goals : null,
            Published = name => name == "accountGoals" ? new Dictionary<string, string> { [RestoredGoal.ToString("N")] = "restored" } : new Dictionary<string, string>()
        });
    }

    static object Note(Guid id, Guid? goal) => new
    {
        id,
        details = new { zone = "Elwynn Forest", x = 10.5, y = 20, note = "Rare spawn", attachment = goal is null ? null : new { kind = 1, key = goal.Value.ToString("D") } },
        savedAt = "2031-06-01T10:00:00+00:00"
    };

    [Fact] public void should_restore_the_notes_whose_goal_was_restored() => _restore.Events.Count.ShouldEqual(2);
    [Fact] public void should_skip_the_note_of_a_goal_that_was_left_out() => _restore.Skipped.ShouldEqual(1);
    [Fact] public void should_count_the_skip_as_a_missing_goal() => _restore.MissingReferenceCode.ShouldEqual(WorkspaceImportWarnings.PlaceNoteGoalNotFound);
    [Fact] public void should_keep_the_default_summary_row() => _restore.Summaries.ShouldBeNull();
}
