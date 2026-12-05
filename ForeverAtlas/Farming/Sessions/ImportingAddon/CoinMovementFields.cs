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
        var totals = fields.Array("rows", ReadTotal, 6) ?? throw fields.Invalid("rows", "must contain coin movement totals");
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

    static CoinWindowTotal ReadTotal(SavedVariablesFields fields) => new(fields.Text("kind") switch
    {
        "other" => CoinWindowKind.Other,
        "vendor" => CoinWindowKind.Vendor,
        "mailbox" => CoinWindowKind.Mailbox,
        "trade" => CoinWindowKind.Trade,
        "auctionHouse" => CoinWindowKind.AuctionHouse,
        "questTurnIn" => CoinWindowKind.QuestTurnIn,
        _ => throw fields.Invalid("kind", "must be a supported window kind")
    }, ReadCopper(fields, "inCopper"), ReadCopper(fields, "outCopper"));

    static long ReadCopper(SavedVariablesFields fields, string field) => fields.Integer(field) is >= 0 and <= MaxSafeLuaInteger and var amount
        ? amount : throw fields.Invalid(field, "must be a nonnegative safe Lua integer");
}
