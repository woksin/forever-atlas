namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class BagBindingFields
{
    const long MaxUnixSecond = 253_402_300_799;

    internal static ItemBinding? Kind(SavedVariablesFields item) => item.Take("binding") switch
    {
        LuaString { Value: "soulbound" } => ItemBinding.Soulbound,
        LuaString { Value: "bindOnEquip" } => ItemBinding.BindOnEquip,
        LuaString { Value: "bindOnUse" } => ItemBinding.BindOnUse,
        LuaString { Value: "account" } => ItemBinding.Account,
        _ => null
    };

    internal static GroupLootTradeWindow? TradeWindow(SavedVariablesFields item, DateTimeOffset? observedAt)
    {
        if (item.Take("tradeWindow") is not LuaTable { Entries.Count: 2 } fields ||
            !fields.TryGetField("remainingSeconds", out var duration) ||
            duration is not LuaNumber { Integer: long seconds } || seconds is <= 0 or > GroupLootTradeWindow.MaximumSeconds ||
            !fields.TryGetField("readAt", out var time) ||
            time is not LuaNumber { Integer: long readAt } || readAt is <= 0 or > MaxUnixSecond) return null;

        var window = new GroupLootTradeWindow((int)seconds, DateTimeOffset.FromUnixTimeSeconds(readAt));
        return window.IsValid(observedAt) ? window : null;
    }
}
