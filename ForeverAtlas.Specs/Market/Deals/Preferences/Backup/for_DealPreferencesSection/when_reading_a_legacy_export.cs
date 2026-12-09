using System.Text.Json;
using ForeverAtlas.Market.Deals.Preferences.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Market.Deals.Preferences.Backup.for_DealPreferencesSection;

public class when_reading_a_legacy_export : Specification
{
    const string Thresholds = """{"belowTypicalPercent":60,"maxScanAgeHours":24,"showStale":false,"minimumHistorySamples":6,"minimumConfidence":"medium","minimumProfitCopper":0,"kinds":["below-typical"]}""";
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly DealPreferencesSection _section = new(null!);
    JsonElement _value;
    BackupEntry[] _preview = [];
    BackupSectionPlan _restore = null!;

    void Establish() => _value = JsonDocument.Parse($$"""{"thresholds":{{Thresholds}},"excludedItemIds":[13463,2589]}""").RootElement;

    void Because()
    {
        _preview = _section.Preview(_value, BackupJson.PreviewSide);
        _restore = _section.Restore(_value, BackupJson.RestoreContext(_workspace, _ => null));
    }

    [Fact]
    public void should_key_the_thresholds_row_thresholds_and_each_item_by_its_id() =>
        _preview.Select(row => row.Key).ShouldEqualInOrder("thresholds", "13463", "2589");

    [Fact]
    public void should_set_the_thresholds_then_exclude_each_item() =>
        _restore.Events.Select(entry => entry.Event.GetType().Name).ShouldEqualInOrder("DealThresholdsSet", "DealItemExclusionChanged", "DealItemExclusionChanged");

    [Fact]
    public void should_report_the_thresholds_and_the_items_as_one_row() =>
        _restore.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqualInOrder(("dealPreferences", 3, 0));
}
