using System.Text.Json;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_reading_an_own_mail_receipt : Specification
{
    NormalizationResult _result = null!;

    void Because() => _result = ForeverAtlasSavedVariablesNormalizer.Normalize(LuaDataParser.Parse("""
        ForeverAtlasDB = {
          schema = 1, addonVersion = "0.2", accountToken = "fixture-account", deviceId = "fixture-device",
          exportGeneration = 1, gameBuild = "Classic", exportedAt = 1764849300,
          knownCharacters = { sender = { name = "Roster only", realm = "FixtureRealm" } },
          characters = {
            sender = { name = "Fixture Sender", observedAt = 1764849300 },
            recipient = { name = "Fixture Recipient", observedAt = 1764849300, sections = {
              ownMailTransfers = { version = 1, completeness = "partial", observedAt = 1764849300, records = {
                { recordId = "fa-sent-1234abcd", senderKey = "sender", sentAt = 1764849200, completedAt = 1764849300,
                  moneyCopper = 500, items = { { itemId = 2780, quantity = 2 } } },
              } },
            } },
          },
        }
        """, LuaParseLimits.Default).Values!);

    [Fact]
    public void should_resolve_the_receipt_sender_to_the_imported_character_key()
    {
        var characters = _result.AccountExport!.Characters.ToArray();
        characters.Single(character => character.Name.Value == "Fixture Recipient").Sections.OwnMailTransfers!.Single().SenderKey
            .ShouldEqual(characters.Single(character => character.Name.Value == "Fixture Sender").SourceCharacterKey);
    }

    [Fact]
    public void should_keep_the_login_roster_private() => JsonSerializer.Serialize(_result.AccountExport).Contains("Roster only", StringComparison.Ordinal).ShouldBeFalse();
}
