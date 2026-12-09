using System.Text.Json;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Backup;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Market.Watchlist.Backup.for_WatchlistSection;

public class when_reading_a_legacy_export : Specification
{
    static readonly Guid HeldGroup = new("0c0c0c0c-0000-4000-8000-000000000001");
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly WatchlistSection _section = new(null!);
    JsonElement _value;
    BackupEntry[] _preview = [];
    BackupSectionPlan _restore = null!;

    void Establish() => _value = JsonDocument.Parse($$$"""
        [{"marketKey":"eu/forever/alliance","itemId":13463,"alertBelowCopper":100,"alertAboveCopper":900,"addedAt":"2031-05-04T00:00:00+00:00",
          "organization":{"groupIds":["{{{HeldGroup:D}}}"],"tags":["Herbs"]}}]
        """).RootElement;

    void Because()
    {
        _preview = _section.Preview(_value, BackupPreviewSide.Empty);
        // The group is held by the destination; no incoming group was selected, so nothing was published.
        var held = JsonSerializer.SerializeToElement(new[] { new WatchlistGroup(HeldGroup, "Materials") });
        _restore = _section.Restore(_value, new BackupRestoreContext
        {
            Workspace = _workspace,
            Character = _ => null,
            Merge = new() { Live = name => name == "watchlistGroups" ? held : null }
        });
    }

    [Fact]
    public void should_add_organize_and_set_the_band_in_that_order() =>
        _restore.Events.Select(entry => entry.Event.GetType()).Select(type => type.Name)
            .ShouldEqualInOrder("ItemAddedToWatchlist", "WatchlistItemOrganized", "WatchlistAlertThresholdSet");

    [Fact]
    public void should_keep_the_time_the_item_was_added() =>
        _restore.Events.Select(entry => (DateTimeOffset?)entry.Occurred).Distinct().ShouldEqualInOrder((DateTimeOffset?)new DateTimeOffset(2031, 5, 4, 0, 0, 0, TimeSpan.Zero));

    [Fact]
    public void should_report_one_row_for_the_entry_though_three_events_were_planned() =>
        _restore.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqualInOrder(("watchlist", 1, 0));

    [Fact]
    public void should_key_the_preview_by_market_and_item_and_compare_the_band_and_organization() =>
        (_preview.Single().Key, _preview.Single().Content.StartsWith("[100,900,\"", StringComparison.Ordinal)).ShouldEqual(("[\"eu/forever/alliance\",13463]", true));
}
