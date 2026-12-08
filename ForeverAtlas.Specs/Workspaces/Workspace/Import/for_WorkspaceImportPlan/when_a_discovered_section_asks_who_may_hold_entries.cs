using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

/// <summary>What the builder feeds a discovered section from the state the legacy sections use: who is an active owner, which
/// identities are linked aliases, whether the restore is a merge and which items the catalog holds.</summary>
public class when_a_discovered_section_asks_who_may_hold_entries : given.an_exported_workspace
{
    readonly given.a_recording_backup_section _recording = new("recordedSection");
    readonly CharacterId _archived = CharacterId.New();
    readonly CharacterId _alias = CharacterId.New();
    readonly CharacterId _kept = CharacterId.New();
    BackupRestoreContext? _newContext;
    BackupRestoreContext? _mergeContext;

    void Establish() => _export.FeatureSections.Add(_recording.Name, System.Text.Json.JsonSerializer.SerializeToElement(new[] { 1 }));

    void Because()
    {
        var document = WorkspaceImportFile.Read(Serialized(), Options, out _refusal, BackupOwnerCatalog.With([_recording]))!;
        _plan = WorkspaceImportPlan.Build(document, "Restored", out _refusal);
        _newContext = _recording.Context;

        var seed = new WorkspaceMergeSeed(WorkspaceId.New(), "salt-", new Dictionary<(string, string), CharacterId>(), [], [],
            false,
            IdentityRoutes: [new(_alias.Value, _kept.Value)], ArchivedCharacters: [_archived.Value]);
        WorkspaceImportPlan.BuildInto(document.Export, seed, out _, null, document.Translators, json: document.Json);
        _mergeContext = _recording.Context;
    }

    [Fact]
    public void should_let_a_new_import_place_entries_on_a_character_it_enters() =>
        (_newContext!.IsActiveOwner(NewBankerId), _newContext.IsLinkedAlias(NewBankerId), _newContext.IsMerge).ShouldEqual((true, false, false));

    [Fact]
    public void should_not_let_a_merge_place_entries_on_an_archived_character() =>
        (_mergeContext!.IsActiveOwner(_archived), _mergeContext.IsLinkedAlias(_archived)).ShouldEqual((false, false));

    [Fact]
    public void should_not_let_a_merge_place_entries_on_a_linked_alias() =>
        (_mergeContext!.IsActiveOwner(_alias), _mergeContext.IsLinkedAlias(_alias), _mergeContext.IsActiveOwner(_kept)).ShouldEqual((false, true, true));

    [Fact]
    public void should_tell_a_merge_from_a_new_import_and_know_no_item_the_file_did_not_carry() =>
        (_mergeContext!.IsMerge, _newContext!.IsMerge, _newContext.ItemInfo(13444), _mergeContext.ItemInfo(13444)).ShouldEqual((true, false, false, false));
}
