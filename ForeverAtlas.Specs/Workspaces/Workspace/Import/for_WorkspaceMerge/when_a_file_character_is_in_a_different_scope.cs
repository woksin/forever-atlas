using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceMerge;

public class when_a_file_character_is_in_a_different_scope
{
    [Theory]
    [InlineData("Unknown", null)]
    [InlineData("PvP", null)]
    [InlineData("PvE", "OtherRealm")]
    public void should_warn_and_refuse_to_merge_the_characters(string ruleset, string? realm)
    {
        var now = new DateTimeOffset(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
        var workspace = WorkspaceId.New();
        AccountAlias alias = "fixture-account";
        SourceCharacterKey key = "fixture-key";
        var id = CharacterId.For(workspace, alias, key);
        var character = new ExportedCharacter(key, "Fixture Mage", "Mage", "Human", 35, "Alliance", now, new(), Ruleset: new("PvE"));
        var account = new AccountExport(1, "workspace-snapshot:one", "workspace-snapshot", alias, new("test", "1", 1),
            new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), now, [character]);
        var here = new WorkspaceExport(2, false, [account], CharacterIdentities: [new(id.Value, alias, key)]);
        var build = realm is not null ? new ExportedClientBuild(SectionCompleteness.Partial, now, null, null, null, null, null, null, realm) : null;
        var incoming = character with { Ruleset = new(ruleset), Sections = new(ClientBuild: build) };
        var file = new WorkspaceExport(2, false, [account with { Characters = [incoming] }]);
        var merge = new WorkspaceMerge(workspace, new(file, [], "fixture-fingerprint"), here,
            new WorkspaceContents(workspace, false, [id.Value], []), null, null, new JsonSerializerOptions(JsonSerializerDefaults.Web),
            FarmSessionBackupKeys.Empty, new Dictionary<CharacterId, string?> { [id] = "HeldRealm" });
        var choice = new Dictionary<string, WorkspaceMergeChoice> { [WorkspaceImportSections.Characters] = WorkspaceMergeChoice.Import };

        var preview = merge.Read(choice, null);

        preview.Sections.Single(section => section.Section == WorkspaceImportSections.Characters).Blocked.ShouldBeTrue();
        preview.Warnings.Single(warning => warning.Code == WorkspaceMergeWarnings.RulesetMismatch).Count.ShouldEqual(1);
        merge.Plan(choice, null, out _).ShouldBeNull();
    }
}
