using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Farming.Places.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Farming.Places.Backup.for_PlaceNotesSection;

public class when_previewing_notes_for_a_merge : Specification
{
    static readonly Guid Goal = new("0b0b0b0b-0000-4000-8000-000000000001");
    BackupEntry[] _rows = [];

    void Because()
    {
        var tree = JsonSerializer.SerializeToElement(new[]
        {
            new { id = Goal, name = " Epic  Mount ", target = new { measure = 1 }, owners = Array.Empty<Guid>(), dependsOn = Array.Empty<Guid>(), definedAt = "2031-06-01T10:00:00+00:00" }
        });
        var notes = JsonSerializer.SerializeToElement(new[]
        {
            new { id = Guid.NewGuid(), details = new { zone = "Elwynn", note = " Rare spawn ", attachment = new { kind = 1, key = Goal.ToString("D") } }, savedAt = "2031-06-01T10:00:00+00:00" }
        });
        _rows = new PlaceNotesSection(Substitute.For<IReadModels>()).Preview(notes, new BackupPreviewSide { Json = BackupJson.Options, Dependency = name => name == "accountGoals" ? tree : null });
    }

    [Fact] public void should_key_a_goal_attachment_by_the_goal_path_not_its_id() => _rows.Single().Key.ShouldContain("EPIC MOUNT");
    [Fact] public void should_compare_the_trimmed_note_text() => _rows.Single().Content.ShouldEqual("Rare spawn");
}
