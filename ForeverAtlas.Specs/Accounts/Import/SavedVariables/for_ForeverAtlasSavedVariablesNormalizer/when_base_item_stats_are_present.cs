using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Inventory.ItemCatalog;

namespace ForeverAtlas.Specs.Accounts.Import.SavedVariables.for_ForeverAtlasSavedVariablesNormalizer;

public class when_base_item_stats_are_present : Specification
{
    NormalizationResult _result = null!;

    void Because() => _result = ForeverAtlasSavedVariablesNormalizer.Normalize(LuaDataParser.Parse("""
        ForeverAtlasDB = {
            schema = 1, addonVersion = "0.2", accountToken = "fixture-account", deviceId = "fixture-device",
            exportGeneration = 1, gameBuild = "Classic", exportedAt = 1764849300,
            characters = { example = { name = "Example", observedAt = 1764849300, sections = {
                bags = { completeness = "complete", observedAt = 1764849300, items = {
                    { itemId = 9951001, location = "bag:0:1", quantity = 1, suffixFree = true },
                    { itemId = 9951001, location = "bag:0:2", quantity = 1, suffixFree = false },
                    { itemId = 9951001, location = "bag:0:3", quantity = 1 },
                } },
            } } },
            items = { version = 3, suffixStatsSkipped = 1, byId = {
                [9951001] = { observedAt = 1764849290, name = "Demo vest", equipSlot = "INVTYPE_CHEST", requiredLevel = 10,
                    stats = { ITEM_MOD_STAMINA_SHORT = 2, CLIENT_FRACTION = 1.5, RESISTANCE0_NAME = 5 }, armor = 5 },
                [9951002] = { observedAt = 1764849290, name = "Unreadable stats", stats = {} },
            } },
        }
        """, LuaParseLimits.Default).Values!);

    [Fact]
    public void should_preserve_the_client_tokens_values_and_available_armor()
    {
        var item = _result.AccountExport!.Items!.Single(item => item.ItemId == 9951001);
        item.Stats!.Single(stat => stat.Token == "ITEM_MOD_STAMINA_SHORT").ShouldEqual(new ObservedItemStat("ITEM_MOD_STAMINA_SHORT", 2));
        item.Stats!.Single(stat => stat.Token == "CLIENT_FRACTION").Value.ShouldEqual(1.5m);
        item.Armor.ShouldEqual(5);
    }

    [Fact]
    public void should_keep_an_empty_stat_read_unknown() =>
        _result.AccountExport!.Items!.Single(item => item.ItemId == 9951002).Stats.ShouldBeNull();

    [Fact]
    public void should_distinguish_base_random_suffix_and_unknown_holdings()
    {
        var items = _result.AccountExport!.Characters.Single().Sections.Bags!.Items!.ToArray();
        items[0].SuffixFree.ShouldEqual(true);
        items[1].SuffixFree.ShouldEqual(false);
        items[2].SuffixFree.ShouldBeNull();
    }
}
