using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Progression.Leveling.Backup.for_LevelingTargetsSection;

public class when_reading_a_legacy_export : Specification
{
    static readonly Guid SourceCharacter = new("0b0b0b0b-0000-4000-8000-000000000001");
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _destination = new(Guid.NewGuid());
    LevelingTargetsSection _section = null!;
    WorkspaceImportDocument? _document;
    BackupEntry[] _preview = [];
    BackupSectionPlan? _restore;

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        var content = $$"""
            {
                "schemaVersion": 2,
                "isDemo": false,
                "accountExports": [],
                "levelingTargets": [{"characterId":"{{SourceCharacter:D}}","level":60,"date":"2031-06-01"}]
            }
            """;
        _document = WorkspaceImportFile.Read(content, BackupJson.Options, out _, BackupOwnerCatalog.With([_section]));
        if (_document is null) return;

        var value = _document.Export.FeatureSections["levelingTargets"];
        _preview = _section.Preview(value, BackupPreviewSide.Empty);
        _restore = _section.Restore(value, BackupRestoreContext.FromResolver(_workspace, id => id == SourceCharacter ? _destination : null));
    }

    [Fact]
    public void should_accept_the_legacy_export() => _document.ShouldNotBeNull();

    [Fact]
    public void should_report_no_unknown_sections() => _document!.UnknownSections.ShouldBeEmpty();

    [Fact]
    public void should_preview_the_original_character_level_and_date()
    {
        var entry = _preview.Single();
        (entry.Character, entry.Content).ShouldEqual(((Guid?)SourceCharacter, "60:2031-06-01"));
    }

    [Fact]
    public void should_restore_the_target_for_the_remapped_character() =>
        _restore!.Events.Single().Event.ShouldEqual(new LevelingTargetSet(_workspace, new(_destination, 60, "2031-06-01")));

    [Fact]
    public void should_restore_the_target_on_the_destination_workspace_stream() =>
        _restore!.Events.Single().EventSourceId.Value.ShouldEqual(_workspace.Value.ToString("D"));
}
