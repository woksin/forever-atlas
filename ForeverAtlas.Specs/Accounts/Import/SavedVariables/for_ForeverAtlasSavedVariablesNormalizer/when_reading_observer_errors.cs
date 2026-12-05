using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_reading_observer_errors : Specification
{
    [Theory]
    [InlineData("bags")]
    [InlineData("probe:deaths")]
    [InlineData("probe:xpGains")]
    public void should_keep_a_valid_failure_summary_among_invalid_rows(string observer)
    {
        var result = Read($"{{ observer = 'xpGains' }}, {Row(observer, "Restricted client value", 2)}, {Row("probe:unknown", "Restricted client value", 2)}");
        var failure = result.AccountExport!.Characters.Single().Sections.ObserverErrors!.Rows.Single();
        failure.ShouldEqual(new ObserverFailure(observer, "Restricted client value", 2,
            DateTimeOffset.FromUnixTimeSeconds(1764849290), DateTimeOffset.FromUnixTimeSeconds(1764849300), "0.2", "12345"));
    }

    [Theory]
    [InlineData("bags", "C:/Atlas/Player-Realm/Bag.lua:12", 2)]
    [InlineData("Player-Realm", "Restricted client value", 2)]
    [InlineData("bags", "Restricted client value", 1000001)]
    public void should_import_the_character_without_a_ledger_when_no_row_is_valid(string observer, string message, int count) =>
        Read(Row(observer, message, count)).AccountExport!.Characters.Single().Sections.ObserverErrors.ShouldBeNull();

    static string Row(string observer, string message, int count) => $$"""
        { observer = "{{observer}}", message = "{{message}}", count = {{count}},
            firstAt = 1764849290, lastAt = 1764849300, addonVersion = "0.2", clientBuild = "12345" }
        """;

    static NormalizationResult Read(string rows) =>
        ForeverAtlasSavedVariablesNormalizer.Normalize(LuaDataParser.Parse($$"""
            ForeverAtlasDB = {
                schema = 1, addonVersion = "0.2", accountToken = "fixture-account", deviceId = "fixture-device",
                exportGeneration = 1, gameBuild = "Forever", exportedAt = 1764849300,
                characters = { example = { name = "Example", observedAt = 1764849300, sections = {
                    observerErrors = { version = 1, completeness = "partial", observedAt = 1764849300,
                        rows = { {{rows}} } },
                } } },
            }
            """, LuaParseLimits.Default).Values!);
}
