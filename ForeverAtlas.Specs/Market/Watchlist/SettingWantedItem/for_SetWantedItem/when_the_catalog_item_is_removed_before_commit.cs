using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Market.Watchlist.SettingWantedItem.for_SetWantedItem;

public class when_the_catalog_item_is_removed_before_commit : Specification
{
    const int ItemId = 13463;
    readonly CommandScenario<SetWantedItem> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly CharacterId _owner = CharacterId.New();
    CommandResult _result = null!;

    void Establish()
    {
        var observedAt = new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero);
        var catalogSource = ItemInfoId.For(_workspace, ItemId);
        _scenario.Given.ForEventSource(_workspace).Events(
            new WorkspaceCreated(new("Personal"), false), new WantedItemSet(_owner, 2, null, null));
        _scenario.Given.ForEventSource(_owner).Events(new CharacterObserved(
            _workspace, ImportBatchId.For(_workspace, "initial"), "account", "alt", "Alt", null, null, 60, null, "eu", "forever", observedAt, false));
        _scenario.Given.ForEventSource(catalogSource).Events(new ItemInfoObserved(_workspace, new(ItemId, observedAt, "Dreamfoil", 1)));
        _scenario.AppendConcurrently(catalogSource, new WorkspaceItemRemoved());
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, _owner, ItemId));

    [Fact]
    public void should_refuse_the_stale_catalog_link() => _result.ValidationResults.ShouldContain(rule =>
        rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_wanted_item() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
