using System.Text.Json;
using ForeverAtlas.Market.Deals.Preferences.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Market.Deals.Preferences.Backup.for_DealPreferencesSection;

public class when_a_value_is_not_something_the_screens_could_have_saved : Specification
{
    const string Valid = """{"belowTypicalPercent":60,"maxScanAgeHours":24,"showStale":false,"minimumHistorySamples":6,"minimumConfidence":"medium","minimumProfitCopper":0,"kinds":["underpriced"]}""";
    const string Refusal = "The deal preferences section is not something Forever Atlas would have exported, so nothing was imported.";
    readonly DealPreferencesSection _section = new(null!);

    [Theory]
    [InlineData("""{"excludedItemIds":[1]}""")]
    [InlineData("""{"thresholds":{"kinds":null},"excludedItemIds":[1]}""")]
    [InlineData("""{"thresholds":{"belowTypicalPercent":0,"maxScanAgeHours":24,"showStale":false,"minimumHistorySamples":6,"minimumConfidence":"medium","minimumProfitCopper":0,"kinds":[]},"excludedItemIds":[]}""")]
    [InlineData("""{"thresholds":VALID,"excludedItemIds":[0]}""")]
    [InlineData("""{"thresholds":VALID,"excludedItemIds":[7,7]}""")]
    [InlineData("""{"thresholds":VALID}""")]
    public void should_refuse_with_the_legacy_text(string json)
    {
        var value = JsonDocument.Parse(json.Replace("VALID", Valid)).RootElement;
        _section.Restore(value, BackupJson.RestoreContext(WorkspaceId.New(), _ => null)).Refusal.ShouldEqual(Refusal);
    }
}
