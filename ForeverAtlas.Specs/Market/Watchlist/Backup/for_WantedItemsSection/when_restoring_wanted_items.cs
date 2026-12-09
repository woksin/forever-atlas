using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Watchlist.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Market.Watchlist.Backup.for_WantedItemsSection;

public class when_restoring_wanted_items : Specification
{
    static readonly Guid Active = new("0d0d0d0d-0000-4000-8000-000000000001");
    static readonly Guid Away = new("0d0d0d0d-0000-4000-8000-000000000002");
    readonly WantedItemsSection _section = new(null!);
    BackupSectionPlan _plan = null!;
    BackupSectionPlan _newImportWithoutCatalog = null!;

    static JsonElement Entries() => JsonDocument.Parse($$"""
        [{"ownerId":"{{Active}}","itemId":13463,"targetCopper":100,"note":"Herbs"},
         {"ownerId":"{{Away}}","itemId":13463,"targetCopper":null,"note":null},
         {"ownerId":"{{Active}}","itemId":999,"targetCopper":null,"note":null}]
        """).RootElement;

    void Because()
    {
        var workspace = WorkspaceId.New();
        var active = new CharacterId(Active);
        var away = new CharacterId(Away);
        _plan = _section.Restore(Entries(), new BackupRestoreContext
        {
            Workspace = workspace,
            IsMerge = true,
            Character = id => id == Active ? active : null,
            Entered = id => id == Active ? active : away,
            IsActiveOwner = owner => owner == active,
            ItemInfo = item => item == 13463
        });
        _newImportWithoutCatalog = _section.Restore(Entries(), BackupRestoreContext.FromResolver(workspace, _ => new CharacterId(Active)));
    }

    [Fact]
    public void should_restore_only_the_entry_of_an_active_owner_with_an_observed_item() =>
        (_plan.Events.Count, _plan.Summaries!.Single().Restored, _plan.Summaries!.Single().Skipped).ShouldEqual((1, 1, 2));

    [Fact]
    public void should_warn_per_skip_reason() =>
        _plan.Warnings.OrderBy(pair => pair.Key).Select(pair => (pair.Key, pair.Value)).ShouldEqualInOrder(
            (WorkspaceImportWarnings.WantedItemNotInCatalog, 1), (WorkspaceImportWarnings.WantedItemOwnerUnavailable, 1));

    [Fact]
    public void should_refuse_an_item_the_file_does_not_catalog_in_a_new_import() =>
        _newImportWithoutCatalog.Refusal.ShouldEqual("A wanted item is not something Forever Atlas would have exported, so nothing was imported.");
}
