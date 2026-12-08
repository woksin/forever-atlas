using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Settings.SetupVault.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Settings.SetupVault.Backup.for_AddonSetupVaultSection;

public class when_comparing_with_the_vault : Specification
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    AddonSetupVaultSection _section = null!;
    BackupMatchRows _rows = null!;
    bool _blockedForDemo;
    BackupEntry[] _preview = [];

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        using var document = JsonDocument.Parse($$$"""[{"id":"{{{Guid.NewGuid()}}}","details":{"name":"Raid","addon":"DBM","profileName":"Main"}}]""");
        var value = document.RootElement.Clone();
        _preview = _section.Preview(value, new BackupPreviewSide { Json = Json });
        _rows = new([new(_preview[0], _preview[0], BackupMatchState.Identical)], _preview, _ => new(false, null, false), WorkspaceId.New(), "salt");
        _section.Matched("addonSetupVault", _rows);
        _blockedForDemo = _section.IsBlocked("addonSetupVault", new BackupPreviewSide { Json = Json, DestinationIsDemo = true, Dependency = _ => value });
    }

    [Fact] public void should_show_an_id_already_in_the_vault_as_differing() => _rows.Rows[0].State.ShouldEqual(BackupMatchState.Conflicting);

    [Fact] public void should_never_put_the_vault_content_in_the_row_text() => _preview[0].Content.ShouldEqual(_preview[0].Key);

    [Fact] public void should_block_the_merge_into_the_demo_workspace() => _blockedForDemo.ShouldBeTrue();
}
