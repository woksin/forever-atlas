using System.Text.Json;
using ForeverAtlas.Professions.Specializations.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Professions.Specializations.Backup.for_ProfessionSpecializationsSection;

public class when_a_note_set_is_not_something_forever_atlas_would_have_exported : Specification
{
    // A character with no notes, and an empty character id.
    [Theory]
    [InlineData("""[{"characterId":"11111111-1111-4111-8111-111111111111","entries":[]}]""")]
    [InlineData("""[{"characterId":"00000000-0000-0000-0000-000000000000","entries":[{"professionKey":"x","name":"y"}]}]""")]
    public void should_refuse_with_the_legacy_text_in_both_phases(string notes)
    {
        var value = JsonDocument.Parse(notes).RootElement;
        var section = new ProfessionSpecializationsSection(null!);

        section.Validate(value, BackupValidationPhase.Typed).ShouldEqual("The file contains invalid or duplicate profession specialization notes.");
        section.Restore(value, new BackupRestoreContext { Character = _ => null, Workspace = WorkspaceId.New() }).Refusal
            .ShouldEqual("The profession specializations section is not something Forever Atlas would have exported, so nothing was imported.");
    }
}
