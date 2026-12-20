extern alias connector;

using System.Text.Json;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;
using FarmPace = connector::ForeverAtlas.Connector.FarmPace;
using RecommendationScope = connector::ForeverAtlas.Connector.RecommendationScope;

namespace ForeverAtlas.Specs.Connector.for_FarmPace;

public class when_installing_pace_exports : Specification
{
    const string RouteName = "Lake \"Loop\"";
    DirectoryInfo _root = null!;
    string _output = null!;
    ConnectorSettings _settings = null!;

    void Establish()
    {
        var temp = OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath();
        _root = Directory.CreateDirectory(Path.Combine(temp, $"forever-atlas-spec-{Guid.NewGuid():N}"));
        var addon = Path.Combine(_root.FullName, "_classic_", "Interface", "AddOns", "ForeverAtlas");
        Directory.CreateDirectory(Path.Combine(addon, "Generated"));
        File.WriteAllText(Path.Combine(addon, "ForeverAtlas.toc"), "Generated/FarmPace.lua\n");
        _output = Path.Combine(addon, "Generated", "FarmPace.lua");
        var workspace = Guid.NewGuid();
        _settings = new()
        {
            WorkspaceId = workspace,
            WowRoots = [_root.FullName],
            AddonDirectory = addon,
            FarmPaceInputRoot = _root.FullName,
            FarmPaceScope = new RecommendationScope(workspace, "test-account", "test-character", "farm-pace", "12345")
        };
    }

    [Fact]
    public async Task should_install_route_names_and_realized_rates_as_lua_data()
    {
        var token = TestContext.Current.CancellationToken;
        await Prepare(new[] { RouteName }, _settings.FarmPaceScope!, token);

        (await FarmPace.Write(_settings, "farm-pace.json", token)).ShouldBeTrue();

        var lua = await File.ReadAllTextAsync(_output, token);
        var data = (LuaTable)LuaDataParser.Parse(lua, LuaParseLimits.Default).Values!["ForeverAtlasFarmPace"];
        data.TryGetField("routes", out var routes).ShouldBeTrue();
        var row = (LuaTable)((LuaTable)routes).Entries.Single().Value;
        row.TryGetField("name", out var name).ShouldBeTrue();
        name.ShouldEqual(new LuaString(RouteName));
        row.TryGetField("bestCopperPerHour", out var best).ShouldBeTrue();
        best.ShouldEqual(new LuaNumber(8_000L));
        row.TryGetField("medianCopperPerHour", out var median).ShouldBeTrue();
        median.ShouldEqual(new LuaNumber(3_000L));
    }

    [Theory]
    [InlineData(1, 81, false)]
    [InlineData(107, 12, false)]
    [InlineData(1, 12, true)]
    public async Task should_refuse_mismatched_or_oversized_exports_without_replacing_the_cache(int count, int nameLength, bool wrongWorkspace)
    {
        var token = TestContext.Current.CancellationToken;
        var scope = _settings.FarmPaceScope!;
        if (wrongWorkspace) scope = scope with { WorkspaceId = Guid.NewGuid() };
        var names = Enumerable.Range(0, count).Select(id => $"{id:D3}".PadRight(nameLength, 'a'));
        await Prepare(names, scope, token);
        const string previous = "ForeverAtlasFarmPace = { schema = 1 }\n";
        await File.WriteAllTextAsync(_output, previous, token);

        await Assert.ThrowsAsync<InvalidDataException>(() => FarmPace.Write(_settings, "farm-pace.json", token));
        (await File.ReadAllTextAsync(_output, token)).ShouldEqual(previous);
    }

    Task Prepare(IEnumerable<string> names, RecommendationScope scope, CancellationToken token)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var routes = names.Select(name => new { name, bestCopperPerHour = 8_000, medianCopperPerHour = 3_000 });
        var payload = new { schema = 1, generatedAt = now, expiresAt = now + 3600, scope, routes };
        return File.WriteAllTextAsync(Path.Combine(_root.FullName, "farm-pace.json"), JsonSerializer.Serialize(payload, ConnectorSettings.Json), token);
    }

    void Destroy() => _root.Delete(recursive: true);
}
