using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_reading_quick_notes
{
    [Fact]
    public void should_keep_time_and_clean_controls_from_text_and_zone() =>
        Normalize("""{ text = " Check\t mailbox  ", zone = "Iron\nforge", notedAt = 1764849200 }""").AccountExport!
            .Characters.Single().Sections.QuickNotes!.Single().ShouldEqual(
                new ExportedQuickNote(new("Check mailbox"), DateTimeOffset.FromUnixTimeSeconds(1764849200), new("Ironforge")));

    [Theory]
    [InlineData(26, 1, 1764849200)]
    [InlineData(1, 501, 1764849200)]
    [InlineData(1, 1, 1764849301)]
    public void should_reject_invalid_notes(int count, int length, long notedAt) =>
        Normalize(string.Join(",", Enumerable.Repeat($$"""{ text = "{{new string('x', length)}}", notedAt = {{notedAt}} }""", count)))
            .AccountExport.ShouldBeNull();

    static NormalizationResult Normalize(string notes) => ForeverAtlasSavedVariablesNormalizer.Normalize(LuaDataParser.Parse($$"""
        ForeverAtlasDB = {
          schema = 1, addonVersion = "0.2", accountToken = "fixture-account", deviceId = "fixture-device",
          exportGeneration = 1, gameBuild = "Classic", exportedAt = 1764849300,
          characters = {
            main = { name = "Fixture Main", observedAt = 1764849300, sections = {
              quickNotes = { version = 1, completeness = "partial", observedAt = 1764849300, notes = { {{notes}} } },
            } },
          },
        }
        """, LuaParseLimits.Default).Values!);
}
