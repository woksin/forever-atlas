using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Inventory.ItemCatalog;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_item_information_is_present : Specification
{
    NormalizationResult _result = null!;

    void Because() => _result = ForeverAtlasSavedVariablesNormalizer.Normalize(LuaDataParser.Parse("""
        ForeverAtlasDB = {
            schema = 1, addonVersion = "0.2", accountToken = "fixture-account", deviceId = "fixture-device",
            exportGeneration = 1, gameBuild = "Classic", exportedAt = 1764849300,
            characters = { example = { name = "Example", observedAt = 1764849300, sections = {} } },
            items = { version = 2, byId = {
                [13463] = { observedAt = 1764849290, name = "Dreamfoil", quality = 1, stackSize = 20, vendorSellCopper = 0 },
            } },
        }
        """, LuaParseLimits.Default).Values!);

    [Fact]
    public void should_keep_the_item_key_time_and_only_fields_observed() => _result.AccountExport!.Items!.Single().ShouldEqual(
        new ItemInfoObservation(13463, DateTimeOffset.FromUnixTimeSeconds(1764849290), "Dreamfoil", Quality: 1, StackSize: 20, VendorSellCopper: 0));
}
