using ForeverAtlas.Farming.GatherMate.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Farming.GatherMate.Importing.when_the_file_has_no_usable_snapshot;

public class when_the_file_has_no_usable_snapshot : Specification
{
    [Theory]
    [InlineData("GatherMate2DB = { profiles = {} }")]
    [InlineData("GatherMate2HerbDBDF = { [88001] = { [100500100] = 801 } }")]
    [InlineData("GatherMate2HerbDB = os.execute('should not execute')")]
    [InlineData("GatherMate2HerbDB = { [88001] = { [100500100] = 801, [100500100] = 802 } }")]
    [InlineData("GatherMate2HerbDB = { [88001] = { [100500101] = 801 } }")]
    [InlineData("GatherMate2HerbDB = { [88001] = { [100500100] = 0 } }")]
    public void should_refuse_the_import(string content)
    {
        var id = WorkspaceId.New();
        new ImportGatherMateNodes(id, content).Provide(new WorkspaceContents(id, false, [], []))
            .TryGetResult(out _).ShouldBeFalse();
    }
}
