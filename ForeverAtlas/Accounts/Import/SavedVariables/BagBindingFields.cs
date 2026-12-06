namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class BagBindingFields
{
    internal static ItemBinding? Kind(SavedVariablesFields item) => item.OptionalText("binding") switch
    {
        "soulbound" => ItemBinding.Soulbound,
        "bindOnEquip" => ItemBinding.BindOnEquip,
        "bindOnUse" => ItemBinding.BindOnUse,
        "account" => ItemBinding.Account,
        null => null,
        _ => throw item.Invalid("binding", "must be a supported bag binding kind")
    };

    internal static GroupLootTradeWindow? TradeWindow(SavedVariablesFields item)
    {
        if (item.OptionalObject("tradeWindow") is not { } fields) return null;
        fields.RequireEntryLimit(2);
        return new(fields.Int32("remainingSeconds"), fields.Timestamp("readAt"));
    }
}
