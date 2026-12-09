using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Preferences;

namespace ForeverAtlas.Market.Selling.PostingRules;

internal static class HeldPosting
{
    internal static void Apply(SellAdvice[] rows, SellStack[] stacks, PostingEvidence evidence, AuctionFeeEstimates fees,
        SellThreshold threshold, DateTimeOffset now)
    {
        foreach (var group in Enumerable.Range(0, rows.Length).Where(index => !rows[index].IsBound)
                     .GroupBy(index => (rows[index].CharacterId, rows[index].ItemId)))
        {
            var item = group.Key.ItemId;
            if (evidence.RuleFor(item) is not { } rule) continue;
            var stackSize = evidence.StackFor(rule, item);
            foreach (var index in group)
                rows[index] = rows[index] with { Posting = Suggest(rows[index], stacks[index], rule, stackSize, evidence, fees, threshold, now) };
            Allocate(rows, group, rule, stackSize);
        }
    }

    static PostingSuggestion Suggest(SellAdvice row, SellStack stack, PostingRule rule, int stackSize,
        PostingEvidence evidence, AuctionFeeEstimates fees, SellThreshold threshold, DateTimeOffset now)
    {
        var quote = row.Auction;
        var age = TimeSpan.FromHours(threshold.MaxAgeHours);
        var comparable = quote is { IsFixture: false } && SellValuation.RejectQuote(quote, false, now, age) is null &&
            SellValuation.Rank(quote.Confidence) >= SellValuation.Rank(threshold.MinimumConfidence);
        var vendor = stack.VendorSellCopper ?? (row.Vendor is { } price && price.RecordedAt <= now ? price.UnitCopper : null);
        var floor = evidence.FloorFor(rule, row.Market, row.ItemId, vendor);
        var fee = row.Market is { } market ? fees.For(market, row.ItemId, stackSize, vendor) : null;
        var suggestion = PostingSuggestion.Evaluate(rule, stackSize, quote, comparable, floor?.UnitCopper, fee);
        if (row.Protection.IsProtected) return suggestion.Hold("protected-stock");
        if (stack.Character.IsDemo || !stack.Holding.IsTransferable || !stack.IsCurrent(now)) return suggestion.Hold("stock-unknown");
        return suggestion with { ExpiresAt = Earliest(quote?.ObservedAt + age,
            stack.Holding.ObservedAt?.AddDays(Knowledge.StaleAfterDays), floor?.ExpiresAt) };
    }

    static DateTimeOffset? Earliest(params DateTimeOffset?[] expiries) => expiries.Min();

    static void Allocate(SellAdvice[] rows, IEnumerable<int> group, PostingRule rule, int stackSize)
    {
        // Use only supported current stock, prioritising bags. Keep and cap apply once per character and item, never per row.
        var eligible = group.Where(index => rows[index].Posting?.UnitCopper is > 0)
            .OrderByDescending(index => rows[index].Location == InventoryLocation.Bags).ToArray();
        if (eligible.Length == 0) return;
        var total = eligible.Sum(index => (long)rows[index].Quantity);
        var remaining = Math.Min(Math.Max(0, total - rule.KeepQuantity) / stackSize, rule.PostCap) * stackSize;
        var expires = eligible.Select(index => rows[index].Posting!.ExpiresAt).Min();
        foreach (var index in eligible)
        {
            var row = rows[index];
            var quantity = (int)Math.Min(remaining, row.Quantity);
            remaining -= quantity;
            rows[index] = row with { Posting = quantity == 0 ? row.Posting!.Hold("quantity-limit") :
                row.Posting! with { SuggestedQuantity = quantity, ExpiresAt = expires } };
        }
    }
}
