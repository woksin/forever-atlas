using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_reading_client_build_observations : Specification
{
    const long ObservedAt = 1764849300;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void should_keep_only_reported_facts_without_assigning_a_ruleset(bool hasProbe)
    {
        var fields = hasProbe ? "normalizedRealm = 'ExampleRealm', portal = 'US', projectId = 2, seasonActive = false, activeSeasonId = 0," : "";
        var character = Read(fields).AccountExport!.Characters.Single();
        character.Sections.ClientBuild.ShouldEqual(new ExportedClientBuild(
            SectionCompleteness.Partial, DateTimeOffset.FromUnixTimeSeconds(ObservedAt), "1.15.8", "12345", "Example date", 11508,
            "Example Realm", true, hasProbe ? "ExampleRealm" : null, hasProbe ? "US" : null, hasProbe ? 2 : null,
            hasProbe ? false : null, hasProbe ? 0 : null));
        character.Ruleset.ShouldEqual(GameRuleset.Unknown);
    }

    [Theory]
    [InlineData("projectId = 0")]
    [InlineData("activeSeasonId = -1")]
    [InlineData("seasonActive = 0")]
    [InlineData("portal = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456'")]
    [InlineData("normalizedRealm = ' '")]
    public void should_refuse_invalid_probe_readings(string fields) => Read(fields).AccountExport.ShouldBeNull();

    static NormalizationResult Read(string fields) => ForeverAtlasSavedVariablesNormalizer.Normalize(LuaDataParser.Parse($$"""
        ForeverAtlasDB = {
            schema = 1, addonVersion = "0.2", accountToken = "fixture-account", deviceId = "fixture-device",
            exportGeneration = 1, gameBuild = "Classic", exportedAt = {{ObservedAt}},
            characters = { example = { name = "Example", observedAt = {{ObservedAt}}, sections = {
                clientBuild = { completeness = "partial", observedAt = {{ObservedAt}}, version = "1.15.8", build = "12345",
                    date = "Example date", tocVersion = 11508, realm = "Example Realm", hardcoreActive = true, {{fields}} },
            } } },
        }
        """, LuaParseLimits.Default).Values!);
}
