using System.Text.Json;
using ForeverAtlas.Market.Watchlist.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Market.Watchlist.Backup.for_WatchlistGroupsSection;

public class when_a_group_is_not_something_the_screens_could_have_saved : Specification
{
    const string Suffix = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string Held = "0c0c0c0c-0000-4000-8000-0000000000ff";

    static string? Refusal(string incoming, string? held = null) => new WatchlistGroupsSection(null!).Restore(JsonDocument.Parse(incoming).RootElement,
        new BackupRestoreContext { Character = _ => null, Workspace = WorkspaceId.New(), Live = held is null ? null : JsonDocument.Parse(held).RootElement }).Refusal;

    [Theory]
    [InlineData("""[{"id":"00000000-0000-0000-0000-000000000000","name":"A"}]""", null, "A watchlist group " + Suffix)]
    [InlineData("""[{"id":"0c0c0c0c-0000-4000-8000-000000000001","name":" "}]""", null, "A watchlist group " + Suffix)]
    [InlineData("""[null]""", null, "A watchlist group " + Suffix)]
    [InlineData("""[{"id":"0c0c0c0c-0000-4000-8000-000000000001","name":"A"},{"id":"0c0c0c0c-0000-4000-8000-000000000001","name":"B"}]""", null, "A watchlist group " + Suffix)]
    [InlineData("""[{"id":"0c0c0c0c-0000-4000-8000-000000000001","name":"Herbs"},{"id":"0c0c0c0c-0000-4000-8000-000000000002","name":"HERBS"}]""", null,
        "The watchlist groups section " + Suffix + " Group names must be unique.")]
    [InlineData("""[{"id":"0c0c0c0c-0000-4000-8000-000000000001","name":"herbs"}]""", """[{"id":"0c0c0c0c-0000-4000-8000-0000000000ff","name":"Herbs"}]""",
        "The watchlist groups section " + Suffix + " Group names must be unique.")]
    public void should_refuse_the_whole_import_with_the_legacy_text(string incoming, string? held, string expected) =>
        Refusal(incoming, held).ShouldEqual(expected);

    [Fact]
    public void should_refuse_more_groups_than_a_workspace_holds()
    {
        var rows = string.Join(',', Enumerable.Range(1, 33).Select(index => $$"""{"id":"0c0c0c0c-0000-4000-8000-{{index:D12}}","name":"G{{index}}"}"""));
        Refusal($"[{rows}]").ShouldEqual("The watchlist groups section " + Suffix);
    }
}
