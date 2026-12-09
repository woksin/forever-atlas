using System.Text.Json;
using ForeverAtlas.Characters.Talents.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Characters.Talents.Backup.for_TalentPlansSection;

public class when_a_plan_set_is_not_something_forever_atlas_would_have_exported : Specification
{
    const string Character = "11111111-1111-4111-8111-111111111111";
    const string Build = """{"id":"33333333-3333-4333-8333-333333333333","name":"Build","talents":[]}""";

    // No builds, and a target that names no build of the set.
    [Theory]
    [InlineData("""[{"characterId":"11111111-1111-4111-8111-111111111111","builds":[]}]""")]
    [InlineData("""[{"characterId":"11111111-1111-4111-8111-111111111111","builds":[{"id":"33333333-3333-4333-8333-333333333333","name":"Build","talents":[]}],"targetBuildId":"44444444-4444-4444-8444-444444444444"}]""")]
    [InlineData("[{\"characterId\":\"" + Character + "\",\"builds\":[" + Build + "]},{\"characterId\":\"" + Character + "\",\"builds\":[" + Build + "]}]")]
    public void should_refuse_with_the_legacy_text_in_both_phases(string plans)
    {
        var value = JsonDocument.Parse(plans).RootElement;
        var section = new TalentPlansSection(null!);

        section.Validate(value, BackupValidationPhase.Typed).ShouldEqual("The file contains invalid or duplicate talent plans.");
        section.Restore(value, new BackupRestoreContext { Json = BackupJson.Options, Character = _ => null, Workspace = WorkspaceId.New() }).Refusal
            .ShouldEqual("The talent plans section is not something Forever Atlas would have exported, so nothing was imported.");
    }
}
