using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Market.Watchlist.Backup;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Market.Watchlist.Backup.for_WatchlistGroupsSection;

public class when_reading_a_legacy_export : Specification
{
    static readonly Guid Herbs = new("0c0c0c0c-0000-4000-8000-000000000001");
    static readonly Guid Ore = new("0c0c0c0c-0000-4000-8000-000000000002");
    readonly WorkspaceId _workspace = WorkspaceId.New();
    WatchlistGroupsSection _section = null!;
    JsonElement? _captured;
    BackupEntry[] _preview = [];
    BackupSectionPlan _restore = null!;

    void Establish()
    {
        var models = Substitute.For<IReadModels>();
        models.GetInstanceById<WatchlistGroups>(WatchlistGroupsId.For(_workspace).Value)
            .Returns(Task.FromResult<WatchlistGroups?>(new(WatchlistGroupsId.For(_workspace), _workspace, [new(Ore, "Ore"), new(Herbs, "Herbs")])));
        _section = new(models);
    }

    async Task Because()
    {
        _captured = await _section.Capture(new(_workspace, [], new HashSet<Guid>(), BackupAudience.StoredBackup, false, JsonSerializerOptions.Web), TestContext.Current.CancellationToken);
        var held = JsonSerializer.SerializeToElement(new[] { new WatchlistGroup(Ore, "Ore") });
        var incoming = JsonSerializer.SerializeToElement(new[] { new WatchlistGroup(Herbs, "  Herbs ") });
        _preview = _section.Preview(incoming, BackupPreviewSide.Empty);
        _restore = _section.Restore(incoming, new BackupRestoreContext { Character = _ => null, Workspace = _workspace, Live = held });
    }

    [Fact]
    public void should_capture_the_groups_ordered_by_id() =>
        _captured!.Value.EnumerateArray().Select(row => row.GetProperty("id").GetGuid()).ShouldEqualInOrder(Herbs, Ore);

    [Fact]
    public void should_preview_each_group_by_its_id_and_name() =>
        _preview.Select(row => (row.Key, row.Content)).ShouldEqualInOrder((Herbs.ToString("N"), "  Herbs "));

    [Fact]
    public void should_restore_the_trimmed_name() =>
        _restore.Events.Single().Event.ShouldEqual(new WatchlistGroupChanged(_workspace, Herbs, "Herbs"));

    [Fact]
    public void should_publish_the_held_and_the_incoming_groups() =>
        _restore.Published.Keys.Order().ShouldEqualInOrder(new[] { Herbs, Ore }.Select(id => id.ToString("D")).Order().ToArray());

    [Fact]
    public void should_report_one_row_for_the_incoming_group() =>
        _restore.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqualInOrder(("watchlistGroups", 1, 0));
}
