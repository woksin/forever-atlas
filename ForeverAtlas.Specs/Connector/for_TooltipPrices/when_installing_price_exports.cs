// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

extern alias connector;

using System.Text.Encodings.Web;
using System.Text.Json;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ConnectorSettings = connector::ForeverAtlas.Connector.ConnectorSettings;
using GeneratedAddonFile = connector::ForeverAtlas.Connector.GeneratedAddonFile;
using RecommendationScope = connector::ForeverAtlas.Connector.RecommendationScope;
using TooltipPrices = connector::ForeverAtlas.Connector.TooltipPrices;
using WorkspaceErasureCleanup = connector::ForeverAtlas.Connector.WorkspaceErasureCleanup;

namespace ForeverAtlas.Specs.Connector.for_TooltipPrices;

public class when_installing_price_exports : Specification
{
    const string RecipeName = "Elixir \"of\" [Insight]\\";
    DirectoryInfo _root = null!;
    string _addon = null!;
    ConnectorSettings _settings = null!;

    void Establish()
    {
        var temp = OperatingSystem.IsMacOS() ? "/private/tmp" : Path.GetTempPath();
        _root = Directory.CreateDirectory(Path.Combine(temp, $"forever-atlas-spec-{Guid.NewGuid():N}"));
        _addon = Path.Combine(_root.FullName, "_classic_", "Interface", "AddOns", "ForeverAtlas");
        Directory.CreateDirectory(Path.Combine(_addon, "Generated"));
        File.WriteAllText(Path.Combine(_addon, "ForeverAtlas.toc"), "Generated/TooltipPrices.lua\n");
        var workspace = Guid.NewGuid();
        _settings = new()
        {
            WorkspaceId = workspace,
            WowRoots = [_root.FullName],
            AddonDirectory = _addon,
            TooltipPricesInputRoot = _root.FullName,
            TooltipPricesScope = new RecommendationScope(workspace, "test-account", "test-character", "test-market", "12345")
        };
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task should_preserve_the_price_and_install_optional_data_for_its_schema(int schema)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var row = new Dictionary<string, object>
        {
            ["itemId"] = 123, ["copper"] = 35000, ["observedAt"] = now - 120, ["source"] = "own-scan",
            ["scans"] = 3, ["days"] = 3, ["warmingUp"] = false
        };
        if (schema >= 2) row["bestUse"] = new { kind = "craft", recipeName = RecipeName, gainCopper = 25000 };
        if (schema == 3) row["trend"] = -1;
        var payload = new { schema, generatedAt = now, expiresAt = now + 3600, scope = _settings.TooltipPricesScope, freshForSeconds = 14400, items = new[] { row } };
        await File.WriteAllTextAsync(Path.Combine(_root.FullName, "prices.json"), JsonSerializer.Serialize(payload, ConnectorSettings.Json), cancellationToken);

        (await TooltipPrices.Write(_settings, "prices.json", cancellationToken)).ShouldBeTrue();

        var lua = await File.ReadAllTextAsync(Path.Combine(_addon, "Generated", "TooltipPrices.lua"), cancellationToken);
        WorkspaceErasureCleanup.ReadScope(lua, "ForeverAtlasTooltipPrices").ShouldEqual((Guid?)_settings.WorkspaceId);
        var assignments = LuaDataParser.Parse(lua, LuaParseLimits.Default).Values!;
        var document = (LuaTable)assignments["ForeverAtlasTooltipPrices"];
        document.TryGetField("schema", out var version).ShouldBeTrue();
        version.ShouldEqual(new LuaNumber(schema));
        document.TryGetField("items", out var items).ShouldBeTrue();
        var price = (LuaTable)((LuaTable)items).Entries.Single().Value;
        price.TryGetField("copper", out var copper).ShouldBeTrue();
        copper.ShouldEqual(new LuaNumber(35000L));
        price.TryGetField("trend", out _).ShouldBeFalse(); // The legacy reader rejects unknown price row keys.
        var trend = (assignments.GetValueOrDefault("ForeverAtlasTooltipPriceTrends") as LuaTable)?.Entries.Single();
        trend.ShouldEqual(schema == 3 ? new KeyValuePair<LuaValue, LuaValue>(new LuaNumber(123), new LuaNumber(-1)) : null);
        price.TryGetField("bestUse", out var field).ShouldEqual(schema >= 2);
        if (field is LuaTable verdict)
        {
            verdict.TryGetField("recipeName", out var name).ShouldBeTrue();
            name.ShouldEqual(new LuaString(RecipeName));
            verdict.TryGetField("gainCopper", out var gain).ShouldBeTrue();
            gain.ShouldEqual(new LuaNumber(25000L));
        }
    }

    [Fact]
    public async Task should_install_a_full_cache_without_dropping_any_price_trend_or_trade()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var ids = Enumerable.Range(int.MaxValue - 1000, 1000).ToArray();
        var items = ids.Select(itemId => new
        {
            itemId, copper = 9007199254740991L, observedAt = now, source = "own-scan",
            scans = int.MaxValue, days = int.MaxValue, warmingUp = false, trend = -1
        });
        var lastTrades = ids.Select(itemId => new { itemId, unitCopper = 9007199254740991L, kind = "bought", recordedAt = now });
        var payload = new { schema = 3, generatedAt = now, expiresAt = now + 3600, scope = _settings.TooltipPricesScope, freshForSeconds = 14400, items, lastTrades };
        await File.WriteAllTextAsync(Path.Combine(_root.FullName, "prices.json"), JsonSerializer.Serialize(payload, ConnectorSettings.Json), cancellationToken);

        (await TooltipPrices.Write(_settings, "prices.json", cancellationToken)).ShouldBeTrue();
        var lua = await File.ReadAllTextAsync(Path.Combine(_addon, "Generated", "TooltipPrices.lua"), cancellationToken);
        var assignments = LuaDataParser.Parse(lua, LuaParseLimits.Default).Values!;
        var priceFile = (LuaTable)assignments["ForeverAtlasTooltipPrices"];
        priceFile.TryGetField("items", out var prices).ShouldBeTrue();
        priceFile.TryGetField("lastTrades", out var trades).ShouldBeTrue();
        ((LuaTable)prices).Entries.Count.ShouldEqual(1000);
        ((LuaTable)assignments["ForeverAtlasTooltipPriceTrends"]).Entries.Count.ShouldEqual(1000);
        ((LuaTable)trades).Entries.Count.ShouldEqual(1000);
    }

    [Fact] void should_escape_line_breaks_for_a_quoted_lua_literal()
    {
        const string name = RecipeName + "\nnext line";
        var literal = GeneratedAddonFile.Literal(name);
        var parsed = LuaDataParser.Parse($"name = {literal}", LuaParseLimits.Default);
        parsed.Values!["name"].ShouldEqual(new LuaString(name));
    }

    [Fact]
    public async Task should_reject_a_generated_cache_too_large_for_workspace_erasure()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var bestUse = new { kind = "craft", recipeName = new string('界', 120), gainCopper = 25000 };
        var items = Enumerable.Range(1, 200).Select(id => new
        {
            itemId = id, copper = 35000, observedAt = now, source = "own-scan", scans = 3, days = 3, warmingUp = false, bestUse
        });
        var options = new JsonSerializerOptions(ConnectorSettings.Json) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        var payload = new { schema = 2, generatedAt = now, expiresAt = now + 3600, scope = _settings.TooltipPricesScope, freshForSeconds = 14400, items };
        await File.WriteAllTextAsync(Path.Combine(_root.FullName, "prices.json"), JsonSerializer.Serialize(payload, options), cancellationToken);

        var output = Path.Combine(_addon, "Generated", "TooltipPrices.lua");
        const string previous = "ForeverAtlasTooltipPrices = { schema = 1 }\n";
        await File.WriteAllTextAsync(output, previous, cancellationToken);
        await Assert.ThrowsAsync<InvalidDataException>(() => TooltipPrices.Write(_settings, "prices.json", cancellationToken));
        (await File.ReadAllTextAsync(output, cancellationToken)).ShouldEqual(previous);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void should_treat_packaged_fallbacks_as_unscoped(int schema) =>
        WorkspaceErasureCleanup.ReadScope($"ForeverAtlasTooltipPrices = {{ schema = {schema} }}\n", "ForeverAtlasTooltipPrices").ShouldBeNull();

    void Destroy() => _root.Delete(recursive: true);
}
