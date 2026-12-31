using System.Globalization;
using ForeverAtlas.Localization;

namespace ForeverAtlas.Market.BestUse;

/// <summary>
/// The sentences of the uses of a held item. The page's catalog in <c>bestUseNoteText.ts</c> must have every key.
/// Times are sent as ISO 8601 and money as whole copper, so the page formats them.
/// </summary>
static class BestUseNotes
{
    /// <summary>An item in a sentence: <paramref name="Value"/> is its name, or its number alone when it has none.</summary>
    internal readonly record struct ItemInSentence(string Value, string English);

    internal static ItemInSentence NumberedItem(int itemId, string noun) => new(Number(itemId), $"{noun} #{itemId}");

    internal static EvidenceNote SellNotTradeable() => Note("best-use.sell-not-tradeable", "This item cannot be sold at auction.");

    internal static EvidenceNote SellNoPrice() => Note("best-use.sell-no-price", "No price has been observed for this item in this market.");

    internal static EvidenceNote SellNoListings() => Note("best-use.sell-no-listings", "The market scan has no listings to value this item from.");

    internal static EvidenceNote SellAskOnly() => Note("best-use.sell-ask-only",
        "Only a current ask was observed; there is no supported reference price to value a sale.");

    /// <summary>An empty first value means no method is named, which the page words as an observed price.</summary>
    internal static EvidenceNote SellBasis(string? method, string source, DateTimeOffset? observedAt)
    {
        var text = $"Auction reference ({method ?? "observed price"}) from {source}";
        return observedAt is { } at
            ? Note("best-use.sell-basis", $"{text}, observed {at:u}", method ?? "", source, Time(at))
            : Note("best-use.sell-basis-undated", text, method ?? "", source);
    }

    internal static EvidenceNote VendorNoPrice() => Note("best-use.vendor-no-price", "No vendor sell price has been observed for this item.");

    internal static EvidenceNote VendorBasis(string source, DateTimeOffset? observedAt) => observedAt is { } at
        ? Note("best-use.vendor-basis", $"Vendor sell price from {source}, observed {at:u}", source, Time(at))
        : Note("best-use.vendor-basis-undated", $"Vendor sell price from {source}", source);

    internal static EvidenceNote Recipe(string recipe, int quantity, ItemInSentence made) =>
        Note("best-use.recipe", $"{recipe} → {quantity} × {made.English}", recipe, Number(quantity), made.Value);

    internal static EvidenceNote RecipeDoesNotUseItem() => Note("best-use.craft-unused", "The recipe does not use this item.");

    internal static EvidenceNote CraftedNotTradeable() => Note("best-use.craft-not-tradeable", "The crafted item cannot be sold at auction.");

    internal static EvidenceNote CraftedPriceMissing(ItemInSentence made) => Note("best-use.craft-no-output-price",
        $"No price has been observed for the crafted {made.English} in this market.", made.Value);

    internal static EvidenceNote ReagentCostMissing(int itemId) => Note("best-use.craft-no-reagent-cost",
        $"No cost is known for the other reagent item #{itemId}.", Number(itemId));

    internal static EvidenceNote ValueTooLarge() => Note("best-use.craft-too-large", "The value is too large to represent.");

    internal static EvidenceNote CraftBasis(string recipe, int quantity, ItemInSentence made, long unitCopper, string source,
        DateTimeOffset? observedAt, long otherCopper, int perCraft)
    {
        var observed = observedAt is { } value ? $", observed {value:u}" : "";
        var less = otherCopper > 0 ? $", less {otherCopper} copper of other reagents at their cheapest known cost" : "";
        var text = $"Craft {recipe}: {quantity} × {made.English} sells at {unitCopper} copper each (auction reference, {source}{observed}){less}; uses {perCraft} per craft";
        var key = (otherCopper > 0, observedAt is null) switch
        {
            (true, true) => "best-use.craft-basis-less-others-undated",
            (true, false) => "best-use.craft-basis-less-others",
            (false, true) => "best-use.craft-basis-undated",
            _ => "best-use.craft-basis"
        };
        List<string> values = [recipe, Number(quantity), made.Value, Number(unitCopper), source];
        if (observedAt is { } at) values.Add(Time(at));
        if (otherCopper > 0) values.Add(Number(otherCopper));
        values.Add(Number(perCraft));
        return Note(key, text, [.. values]);
    }

    internal static EvidenceNote NoGoal() => Note("best-use.goal-none", "No open goal asks for this item.");

    internal static EvidenceNote Goal(bool first, string name, string amount, long held) => first
        ? Note("best-use.goal-needed", $"Needed by {name} (needs {amount}, held {held})", name, amount, Number(held))
        : Note("best-use.goal-also", $"{name} (needs {amount}, held {held})", name, amount, Number(held));

    internal static EvidenceNote GoalHasNoCopper() => Note("best-use.goal-no-copper", "A goal has no copper value; keeping the item serves it.");

    static EvidenceNote Note(string key, string text, params string[] values) => new(key, text, values);

    static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    static string Time(DateTimeOffset value) => value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
}
