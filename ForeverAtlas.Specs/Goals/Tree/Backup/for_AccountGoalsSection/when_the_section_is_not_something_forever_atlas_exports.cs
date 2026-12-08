using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Goals.Tree.Backup;
using ForeverAtlas.Specs.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Goals.Tree.Backup.for_AccountGoalsSection;

public class when_the_section_is_not_something_forever_atlas_exports : Specification
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string Id = "0c0c0c0c-0000-4000-8000-000000000011";
    const string Other = "0c0c0c0c-0000-4000-8000-000000000012";

    [Theory]
    [InlineData("""[{"id":"00000000-0000-0000-0000-000000000000","name":"A","target":{"measure":"Manual"},"owners":[],"dependsOn":[],"definedAt":"2031-06-01T10:00:00+00:00"}]""", "An account goal " + Invalid)]
    [InlineData("""[{"id":"0c0c0c0c-0000-4000-8000-000000000011","name":"A","target":{"measure":"Manual"},"owners":[],"parentId":"0c0c0c0c-0000-4000-8000-000000000099","dependsOn":[],"definedAt":"2031-06-01T10:00:00+00:00"}]""", "The account goals section " + Invalid)]
    [InlineData("""[{"id":"0c0c0c0c-0000-4000-8000-000000000011","name":"A","target":{"measure":"Gold","goldGoalId":"0c0c0c0c-0000-4000-8000-000000000077"},"owners":[],"dependsOn":[],"definedAt":"2031-06-01T10:00:00+00:00"}]""", "The account goals section " + Invalid)]
    [InlineData("""[{"id":"0c0c0c0c-0000-4000-8000-000000000011","name":"A","target":{"measure":"Manual"},"owners":[],"parentId":"0c0c0c0c-0000-4000-8000-000000000012","dependsOn":[],"definedAt":"2031-06-01T10:00:00+00:00"},{"id":"0c0c0c0c-0000-4000-8000-000000000012","name":"B","target":{"measure":"Manual"},"owners":[],"parentId":"0c0c0c0c-0000-4000-8000-000000000011","dependsOn":[],"definedAt":"2031-06-01T10:00:00+00:00"}]""", "The account goals section " + Invalid)]
    public void should_refuse_with_the_legacy_text(string json, string expected)
    {
        var plan = new AccountGoalsSection(Substitute.For<IReadModels>()).Restore(JsonDocument.Parse(json).RootElement.Clone(),
            BackupJson.RestoreContext(WorkspaceId.New(), _ => null));
        plan.Refusal.ShouldEqual(expected);
    }

    [Fact]
    public void should_refuse_more_goals_than_a_tree_holds()
    {
        var goals = Enumerable.Range(0, 201).Select(index => new { id = Guid.NewGuid(), name = $"G{index}", target = new { measure = "Manual" }, owners = Array.Empty<Guid>(), dependsOn = Array.Empty<Guid>(), definedAt = "2031-06-01T10:00:00+00:00" });
        var plan = new AccountGoalsSection(Substitute.For<IReadModels>()).Restore(JsonSerializer.SerializeToElement(goals), BackupJson.RestoreContext(WorkspaceId.New(), _ => null));
        plan.Refusal.ShouldEqual("The account goals section " + Invalid);
    }
}
