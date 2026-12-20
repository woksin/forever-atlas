extern alias connector;

using System.Text.Json;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;
using RecommendationScope = connector::ForeverAtlas.Connector.RecommendationScope;
using SessionPlan = connector::ForeverAtlas.Connector.SessionPlan;

namespace ForeverAtlas.Specs.Connector.for_SessionPlan;

public class when_installing_a_session_plan : Specification
{
    const string EmptyCache = "ForeverAtlasSessionPlan = { schema = 1 }\n";
    DirectoryInfo _root = null!;
    ConnectorSettings _settings = null!;
    string _output = null!;

    void Establish()
    {
        var temp = OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath();
        _root = Directory.CreateDirectory(Path.Combine(temp, $"forever-atlas-spec-{Guid.NewGuid():N}"));
        var addon = Path.Combine(_root.FullName, "_classic_", "Interface", "AddOns", "ForeverAtlas");
        Directory.CreateDirectory(Path.Combine(addon, "Generated"));
        File.WriteAllText(Path.Combine(addon, "ForeverAtlas.toc"), "Generated/SessionPlan.lua\n");
        _output = Path.Combine(addon, "Generated", "SessionPlan.lua");
        File.WriteAllText(_output, EmptyCache);
        var workspace = Guid.NewGuid();
        _settings = new()
        {
            WorkspaceId = workspace,
            WowRoots = [_root.FullName],
            AddonDirectory = addon,
            SessionPlanInputRoot = _root.FullName,
            SessionPlanScope = new RecommendationScope(workspace, "test-account", "test-character", "market", "12345")
        };
    }

    [Fact]
    public async Task should_accept_eight_steps_with_eighty_character_titles()
    {
        var token = TestContext.Current.CancellationToken;
        await Prepare(_settings.SessionPlanScope!, 8, 80, 3600, token);

        (await SessionPlan.Write(_settings, "session-plan.json", token)).ShouldBeTrue();
    }

    [Theory]
    [InlineData("scope", 8, 80, 3600)]
    [InlineData("market", 8, 80, 3600)]
    [InlineData("matching", 8, 80, -60)]
    [InlineData("matching", 9, 80, 3600)]
    [InlineData("matching", 8, 81, 3600)]
    public async Task should_refuse_without_replacing_the_cache(string scopeMatch, int count, int titleLength, int expiresIn)
    {
        var token = TestContext.Current.CancellationToken;
        var scope = _settings.SessionPlanScope!;
        scope = scopeMatch switch
        {
            "scope" => scope with { WorkspaceId = Guid.NewGuid() },
            "market" => scope with { Market = "another-market" },
            _ => scope
        };
        await Prepare(scope, count, titleLength, expiresIn, token);

        var refusal = await Catch.Exception(() => SessionPlan.Write(_settings, "session-plan.json", token));

        refusal.ShouldBeOfExactType<InvalidDataException>();
        (await File.ReadAllTextAsync(_output, token)).ShouldEqual(EmptyCache);
    }

    Task Prepare(RecommendationScope scope, int count, int titleLength, int expiresIn, CancellationToken token)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var steps = Enumerable.Range(0, count).Select(startMinute => new { title = new string('a', titleLength), startMinute, minutes = 1 });
        var payload = new { schema = 1, generatedAt = now - 120, expiresAt = now + expiresIn, scope, steps };
        return File.WriteAllTextAsync(Path.Combine(_root.FullName, "session-plan.json"), JsonSerializer.Serialize(payload, ConnectorSettings.Json), token);
    }

    void Destroy() => _root.Delete(recursive: true);
}
