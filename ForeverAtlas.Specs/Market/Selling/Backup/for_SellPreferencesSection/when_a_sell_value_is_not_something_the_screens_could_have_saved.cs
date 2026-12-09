using System.Text.Json;
using ForeverAtlas.Market.Selling.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Market.Selling.Backup.for_SellPreferencesSection;

public class when_a_sell_value_is_not_something_the_screens_could_have_saved : Specification
{
    const string Suffix = "is not something Forever Atlas would have exported, so nothing was imported.";

    static string? Refusal(string sell) => new SellPreferencesSection(null!).Restore(JsonDocument.Parse(sell).RootElement,
        new BackupRestoreContext { Character = _ => null, Workspace = WorkspaceId.New() }).Refusal;

    [Theory]
    [InlineData("""{"keepItemIds":[1,1]}""", "The sell preferences section ")]
    [InlineData("""{"keepItemIds":[]}""", "The sell preferences section ")]
    [InlineData("""{"keepItemIds":[],"postingRules":[{"scope":{"itemId":1}}]}""", "The auction posting rules ")]
    [InlineData("""{"thresholds":{"maxAgeHours":0,"minimumConfidence":"medium","includeFixture":false},"keepItemIds":[]}""", "The sell thresholds ")]
    public void should_refuse_with_the_legacy_text(string sell, string prefix) => Refusal(sell).ShouldEqual(prefix + Suffix);
}
