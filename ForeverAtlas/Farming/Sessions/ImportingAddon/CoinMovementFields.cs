using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Farming.Sessions.Journal;

namespace ForeverAtlas.Farming.Sessions.ImportingAddon;

static class CoinMovementFields
{
    const long MaxSafeLuaInteger = 9_007_199_254_740_991;

    internal static ObservedCoinMovement? Read(SavedVariablesFields session, long? purse, bool moneyGap)
    {
        var fields = session.OptionalObject("coinMovements");
        if (fields is null || fields.OptionalInt32("version") != 1) return null;

        var partial = fields.OptionalBoolean("partial") is true || moneyGap;
        var totals = fields.Array("rows", ReadTotal, 7) ?? throw fields.Invalid("rows", "must contain coin movement totals");
        if (totals.Select(row => row.Kind).Distinct().Count() != totals.Length)
            throw fields.Invalid("rows", "must contain at most one total per window kind");

        var movement = new ObservedCoinMovement(partial, totals);
        if (!partial && (purse is null || movement.NetCopper != purse.Value))
            throw fields.Invalid("rows", "must match the net purse movement when no gaps were reported");
        // Recent individual changes are bounded addon diagnostics. The journal retains the full-session totals.
        fields.Ignore("recent");
        fields.WarnAboutUnknownFields();
        return movement;
    }

    static CoinWindowTotal ReadTotal(SavedVariablesFields fields)
    {
        var kind = fields.Text("kind") switch
        {
            "other" => CoinWindowKind.Other,
            "vendor" => CoinWindowKind.Vendor,
            "mailbox" => CoinWindowKind.Mailbox,
            "trade" => CoinWindowKind.Trade,
            "auctionHouse" => CoinWindowKind.AuctionHouse,
            "questTurnIn" => CoinWindowKind.QuestTurnIn,
            "loot" => CoinWindowKind.Loot,
            _ => throw fields.Invalid("kind", "must be a supported window kind")
        };
        var sources = fields.Array("lootSources", ReadLootSource, LootSourceKind.Count);
        var incoming = ReadCopper(fields, "inCopper");
        var outgoing = ReadCopper(fields, "outCopper");
        if (kind == CoinWindowKind.Loot ? outgoing != 0 || sources?.Sum(source => source.InCopper) > incoming : sources is not null)
            throw fields.Invalid("lootSources", "must attribute only positive loot coin movement within the observed total");
        return new(kind, incoming, outgoing) { LootSources = sources };
    }

    static LootCoinTotal ReadLootSource(SavedVariablesFields fields)
    {
        var amount = ReadCopper(fields, "inCopper");
        if (amount == 0) throw fields.Invalid("inCopper", "must be positive for an attributed loot receipt");
        return new(LootSourceKind.Normalize(fields.Text("sourceKind")), amount);
    }

    static long ReadCopper(SavedVariablesFields fields, string field) => fields.Integer(field) is >= 0 and <= MaxSafeLuaInteger and var amount
        ? amount : throw fields.Invalid(field, "must be a nonnegative safe Lua integer");
}
