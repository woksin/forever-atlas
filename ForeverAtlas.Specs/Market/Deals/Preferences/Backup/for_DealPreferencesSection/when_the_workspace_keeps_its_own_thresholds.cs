using System.Text.Json;
using ForeverAtlas.Market.Deals.Preferences.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Market.Deals.Preferences.Backup.for_DealPreferencesSection;

public class when_the_workspace_keeps_its_own_thresholds : Specification
{
    const string Thresholds = """{"belowTypicalPercent":60,"maxScanAgeHours":24,"showStale":false,"minimumHistorySamples":6,"minimumConfidence":"medium","minimumProfitCopper":0,"kinds":["below-typical"]}""";
    readonly DealPreferencesSection _section = new(null!);
    JsonElement _file;
    JsonElement _merged;
    BackupSectionPlan _restore = null!;

    void Establish() => _file = JsonDocument.Parse($$"""{"thresholds":{{Thresholds}},"excludedItemIds":[13463,2589]}""").RootElement;

    void Because()
    {
        var items = _section.Preview(_file, BackupJson.PreviewSide).Where(row => row.Key != "thresholds");
        _merged = _section.Merge(items);
        _restore = _section.Restore(_merged, new BackupRestoreContext
        {
            Json = BackupJson.Options,
            Workspace = WorkspaceId.New(),
            Character = _ => null,
            IsMerge = true,
            Merge = new() { File = name => name == "dealPreferences" ? _file : null }
        });
    }

    [Fact]
    public void should_leave_the_thresholds_out_of_the_merged_value() => _merged.TryGetProperty("thresholds", out _).ShouldBeFalse();

    [Fact]
    public void should_not_write_the_thresholds() =>
        _restore.Events.Select(entry => entry.Event.GetType().Name).ShouldEqualInOrder("DealItemExclusionChanged", "DealItemExclusionChanged");

    [Fact]
    public void should_still_count_the_thresholds_as_an_entry() =>
        _restore.Summaries!.Select(row => (row.Section, row.Restored, row.Skipped)).ShouldEqualInOrder(("dealPreferences", 3, 0));
}
