using System.Globalization;
using System.Text.Json;
using ForeverAtlas.Market.Opportunities.Fixture;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Market.Opportunities.Lab.for_OpportunityScenario;

static class ScenarioFixtures
{
    internal static JsonElement Read()
    {
        using var json = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "fixtures", "market-reset-fixtures.json")));
        return json.RootElement.Clone();
    }

    internal static OpportunityFixtureSource Source(bool enabled = true) => new(new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { [OpportunityFixtureSource.EnabledSetting] = enabled.ToString() })
        .Build());

    internal static string Copper(this JsonElement value, string property) =>
        value.GetProperty(property).GetInt64().ToString(CultureInfo.InvariantCulture);
}
