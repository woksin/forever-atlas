using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_reading_observer_errors : Specification
{
    [Fact]
    public void should_keep_the_fixed_failure_summary()
    {
        var result = Read("bags", "Restricted client value", 2);
        var failure = result.AccountExport!.Characters.Single().Sections.ObserverErrors!.Rows.Single();
        failure.ShouldEqual(new ObserverFailure("bags", "Restricted client value", 2,
            DateTimeOffset.FromUnixTimeSeconds(1764849290), DateTimeOffset.FromUnixTimeSeconds(1764849300), "0.2", "12345"));
    }

    [Theory]
    [InlineData("bags", "C:/Atlas/Player-Realm/Bag.lua:12", 2)]
    [InlineData("Player-Realm", "Restricted client value", 2)]
    [InlineData("bags", "Restricted client value", 1000001)]
    public void should_refuse_unrecognized_or_unbounded_diagnostics(string observer, string message, int count) =>
        Read(observer, message, count).AccountExport.ShouldBeNull();

    static NormalizationResult Read(string observer, string message, int count) =>
        ForeverAtlasSavedVariablesNormalizer.Normalize(LuaDataParser.Parse($$"""
            ForeverAtlasDB = {
                schema = 1, addonVersion = "0.2", accountToken = "fixture-account", deviceId = "fixture-device",
                exportGeneration = 1, gameBuild = "Forever", exportedAt = 1764849300,
                characters = { example = { name = "Example", observedAt = 1764849300, sections = {
                    observerErrors = { version = 1, completeness = "partial", observedAt = 1764849300,
                        rows = { { observer = "{{observer}}", message = "{{message}}", count = {{count}},
                            firstAt = 1764849290, lastAt = 1764849300, addonVersion = "0.2", clientBuild = "12345" } } },
                } } },
            }
            """, LuaParseLimits.Default).Values!);
}
