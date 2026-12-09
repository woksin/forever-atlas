using ForeverAtlas.Accounts.Import.LootAddons;

namespace ForeverAtlas.Specs.Accounts.Import.LootAddons.for_LootAddonFile;

public class when_the_layout_has_drifted : Specification
{
    [Theory]
    [InlineData(LootAddonFile.Gargul, "GargulDB = { SoftRes = { SoftReserves = { ['Name-Realm'] = { { itemID = 42 } } } } }")]
    [InlineData(LootAddonFile.Gargul, "GargulDB = { SoftRes = { SoftReserves = { { name = 'Name-Realm', Items = { { itemID = 42 } } } } } }")]
    [InlineData(LootAddonFile.Council, "RCLootCouncilDB = { profiles = {} }")]
    [InlineData(LootAddonFile.Council, "RCLootCouncilLootDB = { factionrealm = { ['Alliance - Realm'] = { ['Name-Realm'] = { { lootWon = '|Hitem:42|h[Item]|h', date = '2025/01/02' } } } } }")]
    public void should_refuse_the_incompatible_file(string adapter, string content) =>
        LootAddonFile.Parse(adapter, content).TryGetResult(out _).ShouldBeFalse();
}
