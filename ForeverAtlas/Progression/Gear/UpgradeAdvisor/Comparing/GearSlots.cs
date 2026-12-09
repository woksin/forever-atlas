namespace ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;

static class GearSlots
{
    internal static readonly string[] Names =
    [
        "Head", "Neck", "Shoulders", "Shirt", "Chest", "Waist", "Legs", "Feet", "Wrists", "Hands", "Ring 1", "Ring 2",
        "Trinket 1", "Trinket 2", "Back", "Main hand", "Off hand", "Ranged", "Tabard"
    ];

    internal static int[] For(string slot) => slot switch
    {
        "INVTYPE_HEAD" => [1],
        "INVTYPE_NECK" => [2],
        "INVTYPE_SHOULDER" => [3],
        "INVTYPE_BODY" => [4],
        "INVTYPE_CHEST" or "INVTYPE_ROBE" => [5],
        "INVTYPE_WAIST" => [6],
        "INVTYPE_LEGS" => [7],
        "INVTYPE_FEET" => [8],
        "INVTYPE_WRIST" => [9],
        "INVTYPE_HAND" => [10],
        "INVTYPE_FINGER" => [11, 12],
        "INVTYPE_TRINKET" => [13, 14],
        "INVTYPE_CLOAK" => [15],
        "INVTYPE_WEAPONMAINHAND" or "INVTYPE_2HWEAPON" => [16],
        "INVTYPE_WEAPON" => [16, 17],
        "INVTYPE_WEAPONOFFHAND" or "INVTYPE_SHIELD" or "INVTYPE_HOLDABLE" => [17],
        "INVTYPE_RANGED" or "INVTYPE_RANGEDRIGHT" or "INVTYPE_THROWN" or "INVTYPE_RELIC" => [18],
        "INVTYPE_TABARD" => [19],
        _ => []
    };
}
