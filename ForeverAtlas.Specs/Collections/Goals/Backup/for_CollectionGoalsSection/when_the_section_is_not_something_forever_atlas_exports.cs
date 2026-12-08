using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Collections.Goals.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Collections.Goals.Backup.for_CollectionGoalsSection;

public class when_the_section_is_not_something_forever_atlas_exports : Specification
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    [Theory]
    [InlineData("""[null]""", "A collection goal " + Invalid)]
    [InlineData("""[{"kind":0,"collectibleId":0,"blockMinutes":30}]""", "A collection goal " + Invalid)]
    [InlineData("""[{"kind":0,"collectibleId":5,"blockMinutes":30},{"kind":0,"collectibleId":5,"blockMinutes":60}]""", "A collection goal " + Invalid)]
    public void should_refuse_with_the_legacy_text(string json, string expected)
    {
        var plan = new CollectionGoalsSection(Substitute.For<IReadModels>()).Restore(JsonDocument.Parse(json).RootElement.Clone(),
            BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));
        plan.Refusal.ShouldEqual(expected);
    }

    [Fact]
    public void should_refuse_more_goals_than_a_workspace_holds()
    {
        var goals = Enumerable.Range(1, 201).Select(index => new { kind = 0, collectibleId = index, blockMinutes = 30 });
        var plan = new CollectionGoalsSection(Substitute.For<IReadModels>()).Restore(JsonSerializer.SerializeToElement(goals), BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));
        plan.Refusal.ShouldEqual("The collection goals section " + Invalid);
    }
}
