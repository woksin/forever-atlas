using System.Text.Json.Nodes;
using Cratis.Arc.Chronicle.Testing.Queries;
using Cratis.Arc.Queries;
using Cratis.Arc.Testing.Queries;
using Cratis.Chronicle.Testing;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.DependencyInjection;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Specs.Progression.Leveling.Targets.for_LevelingTargetBook;

public class when_one_character_retires
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_not_show_the_retired_characters_target(bool absorbed)
    {
        await using var scenario = new QueryScenario<LevelingTargetOutlook>();
        scenario.Services.AddSingleton(TimeProvider.System);
        scenario.Services.AddHttpContextAccessor();
        var workspace = WorkspaceId.New();
        var owner = CharacterId.For(workspace, Alias, Ember);
        var retired = CharacterId.For(workspace, Alias, Aster);
        var export = Build(DateTimeOffset.UnixEpoch);
        foreach (var entry in ImportTranslation.Translate(workspace, export, false).Where(entry => entry.Event is CharacterObserved))
            scenario.Given.ForEventSource(entry.EventSourceId).Events(entry.Event);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Workspace"), false),
            new LevelingTargetSet(workspace, new(owner, 40, "2031-06-01")), new LevelingTargetSet(workspace, new(retired, 41, "2031-06-02")));
        var serializer = Defaults.Instance.EventSerializer;
        var payload = JsonNode.Parse(absorbed
            ? $$"""{ "workspaceId": "{{workspace.Value}}", "intoCharacterId": "{{owner.Value}}" }"""
            : $$"""{ "workspaceId": "{{workspace.Value}}" }""")!.AsObject();
        var retirement = await serializer.Deserialize(absorbed ? typeof(CharacterIdentityAbsorbed) : typeof(CharacterArchived), payload);
        var emitted = await serializer.Serialize(retirement);
        Assert.True(JsonNode.DeepEquals(payload, emitted), $"Expected {payload.ToJsonString()}, emitted {emitted.ToJsonString()}.");
        scenario.Given.ForEventSource(retired).Events(retirement);

        var result = await scenario.Perform(nameof(LevelingTargetOutlook.LevelingTargetsInWorkspace),
            new QueryArguments { ["workspaceId"] = workspace.Value }, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, string.Join(Environment.NewLine, result.ExceptionMessages));
        var target = ((IEnumerable<LevelingTargetOutlook>)result.Data!).Single().Target;
        target.CharacterId.ShouldEqual(owner);
        target.Level.ShouldEqual(40);
        target.Date.ShouldEqual("2031-06-01");
    }
}
