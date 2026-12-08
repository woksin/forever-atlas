using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Talents.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Characters.Talents.Backup.for_TalentPlansSection;

public class when_a_character_of_the_file_cannot_be_landed : Specification
{
    static readonly Guid Landed = Guid.Parse("11111111-1111-4111-8111-111111111111");
    static readonly Guid Left = Guid.Parse("22222222-2222-4222-8222-222222222222");
    const string Build = """{"id":"33333333-3333-4333-8333-333333333333","name":"Build","talents":[]}""";

    BackupSectionPlan _plan = null!;

    void Because()
    {
        var file = JsonDocument.Parse(
            $$"""[{"characterId":"{{Landed}}","builds":[{{Build}}],"targetBuildId":"33333333-3333-4333-8333-333333333333"},{"characterId":"{{Left}}","builds":[{{Build}}]}]""").RootElement;
        _plan = new TalentPlansSection(null!).Restore(file,
            new BackupRestoreContext { Json = BackupJson.Options, Character = _ => null, Workspace = WorkspaceId.New(), Entered = id => id == Landed ? new CharacterId(id) : null });
    }

    [Fact] void should_report_the_characters_restored_and_left_out() => _plan.Summaries.ShouldEqualInOrder(new BackupSectionSummary("talentPlans", 1, 1));

    [Fact] void should_warn_once_for_the_character_left_out() =>
        _plan.Warnings.ShouldEqual(new Dictionary<string, int> { [WorkspaceImportWarnings.TalentPlansCharacterUnavailable] = 1 });

    [Fact] void should_append_the_build_and_the_target_of_the_character_landed() => _plan.Events.Count.ShouldEqual(2);
}
