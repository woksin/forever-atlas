using System.Text.Json;
using ForeverAtlas.Market.Watchlist.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Market.Watchlist.Backup.for_WatchlistSection;

public class when_an_entry_is_not_something_the_screens_could_have_saved : Specification
{
    const string Suffix = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string UppercaseMarket = "EU/Forever/Alliance";
    const string Entry = """{"marketKey":"eu/forever/alliance","itemId":13463,"addedAt":"2031-05-04T00:00:00+00:00"}""";

    static string? Refusal(string entries) => new WatchlistSection(null!).Restore(JsonDocument.Parse(entries).RootElement,
        new BackupRestoreContext { Character = _ => null, Workspace = WorkspaceId.New() }).Refusal;

    [Theory]
    [InlineData("[null]")]
    [InlineData("[{\"marketKey\":\"" + UppercaseMarket + "\",\"itemId\":13463,\"addedAt\":\"2031-05-04T00:00:00+00:00\"}]")]
    [InlineData("""[{"marketKey":"eu/forever/alliance","itemId":13463}]""")]
    [InlineData("""[{"marketKey":"eu/forever/alliance","itemId":13463,"alertBelowCopper":900,"alertAboveCopper":100,"addedAt":"2031-05-04T00:00:00+00:00"}]""")]
    [InlineData("[" + Entry + "," + Entry + "]")]
    public void should_refuse_the_entry_with_the_legacy_text(string entries) => Refusal(entries).ShouldEqual("A watchlist entry " + Suffix);

    [Fact]
    public void should_ask_for_the_matching_groups_when_an_entry_names_one_that_is_not_held() =>
        Refusal("""[{"marketKey":"eu/forever/alliance","itemId":13463,"addedAt":"2031-05-04T00:00:00+00:00","organization":{"groupIds":["0c0c0c0c-0000-4000-8000-000000000001"],"tags":[]}}]""")
            .ShouldEqual("A watchlist entry " + Suffix + " Include the matching watchlist groups and valid tags.");
}
