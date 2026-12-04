using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Cratis.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_normalizing_the_golden_fixture : Specification
{
    readonly string _fixtures = Path.Combine(AppContext.BaseDirectory, "fixtures", "savedvariables");
    LuaParseResult _parsed = null!;
    NormalizationResult _normalized = null!;
    JsonNode? _canonical;

    void Establish() => _parsed = LuaDataParser.Parse(File.ReadAllBytes(Path.Combine(_fixtures, "ForeverAtlas.v1.lua")), LuaParseLimits.Default);

    void Because()
    {
        _normalized = ForeverAtlasSavedVariablesNormalizer.Normalize(_parsed.Values!);
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
        options.Converters.Add(new ConceptAsJsonConverterFactory());
        _canonical = JsonSerializer.SerializeToNode(_normalized.AccountExport, options);
    }

    [Fact]
    public void should_match_the_canonical_export() => JsonNode.DeepEquals(_canonical,
        JsonNode.Parse(File.ReadAllText(Path.Combine(_fixtures, "ForeverAtlas.v1.expected.json")))).ShouldBeTrue();

    [Fact]
    public void should_keep_a_missing_region_unknown() => _normalized.AccountExport!.Characters.First().Region.ShouldEqual(GameRegion.Unknown);

    [Fact]
    public void should_warn_about_ignored_fields() => _normalized.Warnings.Count.ShouldEqual(1);

    [Fact]
    public void should_not_expose_original_character_keys() =>
        _canonical!.ToJsonString().Contains("synthetic-player-token-", StringComparison.Ordinal).ShouldBeFalse();
}
