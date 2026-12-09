using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Goals.Gold.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Goals.Gold.Backup.for_GoldGoalsSection;

public class when_the_section_is_not_something_forever_atlas_exports : Specification
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    [Theory]
    [InlineData("""[{"id":"00000000-0000-0000-0000-000000000000","name":"A","targetCopper":10,"paceWindowDays":14,"setAt":"2031-06-01T10:00:00+00:00"}]""", "A gold goal " + Invalid)]
    [InlineData("""[{"id":"0b0b0b0b-0000-4000-8000-000000000001","name":"A","targetCopper":0,"paceWindowDays":14,"setAt":"2031-06-01T10:00:00+00:00"}]""", "The gold goal \"A\" " + Invalid)]
    [InlineData("""[{"id":"0b0b0b0b-0000-4000-8000-000000000001","name":"A","targetCopper":10,"paceWindowDays":14,"setAt":"2031-06-01T10:00:00+00:00"},{"id":"0b0b0b0b-0000-4000-8000-000000000001","name":"B","targetCopper":10,"paceWindowDays":14,"setAt":"2031-06-01T10:00:00+00:00"}]""", "A gold goal " + Invalid)]
    public void should_refuse_with_the_legacy_text(string json, string expected)
    {
        var plan = new GoldGoalsSection(Substitute.For<IReadModels>()).Restore(JsonDocument.Parse(json).RootElement.Clone(),
            BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));
        plan.Refusal.ShouldEqual(expected);
    }

    [Fact]
    public void should_refuse_more_goals_than_a_workspace_holds()
    {
        var goals = Enumerable.Range(0, 51).Select(index => new { id = Guid.NewGuid(), name = $"G{index}", targetCopper = 10, paceWindowDays = 14, setAt = "2031-06-01T10:00:00+00:00" });
        var plan = new GoldGoalsSection(Substitute.For<IReadModels>()).Restore(JsonSerializer.SerializeToElement(goals), BackupRestoreContext.FromResolver(WorkspaceId.New(), _ => null));
        plan.Refusal.ShouldEqual("The gold goals section " + Invalid);
    }
}
