using System.Text;
using System.Text.Json.Nodes;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Testing;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.Backup;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_round_tripping_a_leveling_target : given.an_exported_workspace
{
    readonly WorkspaceId _source = WorkspaceId.New();
    LevelingTargetsSection _section = null!;
    JsonNode? _backup;

    void Establish()
    {
        var models = Substitute.For<IReadModels>();
        var target = new LevelingTarget(new(OldBankerId), new(40), new(new DateOnly(2031, 5, 31)));
        models.GetInstanceById<LevelingTargetBook>(_source.Value)
            .Returns(Task.FromResult<LevelingTargetBook?>(new(_source, [target])));
        _section = new(models);
    }

    async Task Because()
    {
        if (await _section.Capture(
                new(_source, [new(OldBankerId, false)], new HashSet<Guid> { OldBankerId }, BackupAudience.StoredBackup, false, Options), TestContext.Current.CancellationToken) is { } value)
            _export.FeatureSections.Add(_section.Name, value);

        var content = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(_export, Options));
        _backup = JsonNode.Parse(content);
        if (WorkspaceImportFile.Read(content, Options, out _refusal, BackupOwnerCatalog.With([_section])) is { } document)
            _plan = WorkspaceImportPlan.Build(document, "Restored", out _refusal);
    }

    [Fact]
    public void should_keep_the_legacy_top_level_section_and_primitive_row() => JsonNode.DeepEquals(_backup?["levelingTargets"],
        JsonNode.Parse($$"""[{"characterId":"{{OldBankerId:D}}","level":40,"date":"2031-05-31"}]""")).ShouldBeTrue();

    [Fact]
    public async Task should_restore_the_same_target_for_the_remapped_character()
    {
        var planned = await Defaults.Instance.EventSerializer.Serialize(Recorded<LevelingTargetSet>().Single());
        JsonNode.DeepEquals(planned["target"],
            JsonNode.Parse($$"""{"characterId":"{{NewBankerId.Value:D}}","level":40,"date":"2031-05-31"}""")).ShouldBeTrue();
    }
}
