using ForeverAtlas.Accounts.Import.AllTheThings.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Accounts.Import.AllTheThings.Importing.for_ImportAllTheThings;

public class when_the_snapshot_is_not_importable : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();

    [Theory]
    [InlineData("ATTClassicAD = { Quests = { [1] = 1 } }")]
    [InlineData("ATTAccountWideData = { Quests = { [1] = 1, [1] = false } }")]
    [InlineData("ATTAccountWideData = get_collection()")]
    public void should_refuse_legacy_ambiguous_and_nonliteral_input(string content) =>
        new ImportAllTheThings(_workspace, "Fixture", content)
            .Provide(new WorkspaceContents(_workspace, false, [], [])).TryGetResult(out _).ShouldBeFalse();

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void should_not_import_into_deleted_or_demo_workspaces(bool deleted, bool demo) =>
        new ImportAllTheThings(_workspace, "Fixture", "ATTAccountWideData = { Quests = {} }")
            .Provide(new WorkspaceContents(_workspace, deleted, [], [], demo)).TryGetResult(out _).ShouldBeFalse();

    [Fact]
    public void should_refuse_oversized_caches() => new ImportAllTheThings(_workspace, "Fixture", "ATTAccountWideData = { Quests = {" +
        string.Concat(Enumerable.Range(1, 75_001).Select(id => $"[{id}]=1,")) + "} }")
            .Provide(new WorkspaceContents(_workspace, false, [], [])).TryGetResult(out _).ShouldBeFalse();
}
