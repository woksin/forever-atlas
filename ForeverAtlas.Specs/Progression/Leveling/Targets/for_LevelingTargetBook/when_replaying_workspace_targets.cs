using System.Text.Json.Nodes;
using Cratis.Chronicle.Testing;
using Cratis.Chronicle.Testing.ReadModels;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Progression.Leveling.Targets.for_LevelingTargetBook;

public class when_replaying_workspace_targets
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_replace_and_clear_by_payload_and_remove_the_deleted_book(bool deleted)
    {
        using var scenario = new ReadModelScenario<LevelingTargetBook>();
        var workspace = WorkspaceId.New();
        var owner = Guid.NewGuid();
        var sibling = Guid.NewGuid();
        var serializer = Defaults.Instance.EventSerializer;
        JsonObject Set(Guid id, int level, string date) => JsonNode.Parse($$"""
            { "workspaceId": "{{workspace.Value}}", "target": { "characterId": "{{id}}", "level": {{level}}, "date": "{{date}}" } }
            """)!.AsObject();
        var first = Set(owner, 39, "2031-05-30");
        var other = Set(sibling, 52, "2031-06-01");
        var replacement = Set(owner, 40, "2031-05-31");
        var clear = JsonNode.Parse($$"""{ "workspaceId": "{{workspace.Value}}", "characterId": "{{owner}}" }""")!.AsObject();

        var edited = await serializer.Deserialize(typeof(LevelingTargetSet), replacement);
        var cleared = await serializer.Deserialize(typeof(LevelingTargetCleared), clear);
        var emittedSet = await serializer.Serialize(edited);
        var emittedClear = await serializer.Serialize(cleared);
        Assert.True(JsonNode.DeepEquals(replacement, emittedSet) && JsonNode.DeepEquals(clear, emittedClear),
            $"Set: expected {replacement.ToJsonString()}, emitted {emittedSet.ToJsonString()}; clear: expected {clear.ToJsonString()}, emitted {emittedClear.ToJsonString()}.");

        await scenario.Given.ForEventSource(workspace).Events(
            await serializer.Deserialize(typeof(LevelingTargetSet), first), await serializer.Deserialize(typeof(LevelingTargetSet), other), edited);
        Assert.NotNull(scenario.Instance);
        scenario.Instance.Entries.Single(target => target.CharacterId.Value == owner)
            .ShouldEqual(new LevelingTarget(new(owner), new(40), new(new DateOnly(2031, 5, 31))));

        await scenario.Given.ForEventSource(workspace).Events(cleared);
        scenario.Instance.Entries.Single().CharacterId.Value.ShouldEqual(sibling);
        if (deleted)
        {
            await scenario.Given.ForEventSource(workspace).Events(new WorkspaceDeleted());
            scenario.ShouldHaveNoReadModel(workspace);
        }
    }
}
