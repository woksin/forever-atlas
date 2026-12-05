using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Workshop.Enchanting.Yields;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Quests.RewardChoices;

public record RewardPrice(long Copper, DateTimeOffset EvidenceAt, DateTimeOffset? ReceiptAt = null);
public record RewardChoiceValue(QuestRewardChoice Choice, long? VendorCopper, RewardPrice? Market, RewardPrice? Disenchant);
public record RewardOfferValue(string Id, int QuestId, string QuestTitle, DateTimeOffset At, RewardChoiceValue[] Choices);

[ReadModel]
public record QuestRewardValues(CharacterId CharacterId, string CharacterName, RewardOfferValue[] Offers)
{
    public static async Task<IEnumerable<QuestRewardValues>> QuestRewardValuesInWorkspace(WorkspaceId workspaceId, IReadModels models,
        TimeProvider clock, IEnumerable<IItemPriceLookup> lookups)
    {
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false, IsDemo: false }) return [];
        var now = clock.GetUtcNow();
        var characters = await models.Current<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null && !row.IsDemo && row.QuestRewardOffers != null);
        var alts = characters.Select(character => new AltOffers(character, now)).Where(alt => alt.Offers.Length > 0).ToArray();
        var references = new RewardReferences(workspaceId, now, lookups);
        var prices = new Dictionary<MarketKey, IReadOnlyDictionary<int, RewardPrice>>();
        foreach (var market in alts.Where(alt => alt.Market is not null).GroupBy(alt => alt.Market!))
            prices[market.Key] = await references.ForMarket(market.Key, market.SelectMany(alt => alt.PriceIds()).Distinct().ToArray());
        IReadOnlyDictionary<int, RewardPrice> noPrices = new Dictionary<int, RewardPrice>();
        return alts.OrderBy(alt => alt.Character.Name.Value, StringComparer.Ordinal).ThenBy(alt => alt.Character.Id.Value)
            .Select(alt => alt.Value(alt.Market is { } market ? prices[market] : noPrices)).ToArray();
    }

    sealed class RewardReferences(WorkspaceId workspace, DateTimeOffset now, IEnumerable<IItemPriceLookup> lookups)
    {
        public async Task<IReadOnlyDictionary<int, RewardPrice>> ForMarket(MarketKey market, int[] ids)
        {
            var prices = new Dictionary<int, RewardPrice>();
            if (ids.Length == 0) return prices;
            foreach (var lookup in lookups)
            {
                foreach (var (itemId, quote) in await lookup.GetQuotes(market.Value, ids, workspace))
                {
                    if (Supported(quote) is { } price) prices.TryAdd(itemId, price);
                }
            }
            return prices;
        }

        RewardPrice? Supported(ItemPriceQuote quote) =>
            quote is { IsFixture: false, ReferenceCopper: > 0, ObservedAt: { } at } && at <= now
                ? new(quote.ReferenceCopper.Value, at) : null;
    }

    static long? Total(decimal? value, int? quantity)
    {
        if (value is not { } unit || unit < 0 || quantity is not > 0) return null;
        if (unit > QuestRewardChoice.MaximumSafeCopper / (decimal)quantity.Value) return null;
        return (long)(unit * quantity.Value);
    }

    sealed class AltOffers(CharacterDetail character, DateTimeOffset now)
    {
        public CharacterDetail Character => character;
        public MarketKey? Market { get; } = OwnAuction.MarketOf(character);
        public QuestRewardOffer[] Offers { get; } = [.. (character.QuestRewardOffers?.Rows ?? []).Where(row => row.At <= now)
            .OrderByDescending(row => row.At).ThenBy(row => row.Id, StringComparer.Ordinal).DistinctBy(row => row.QuestId)];

        readonly Dictionary<int, DisenchantReceipt> _receipts = (character.DisenchantYields?.Rows ?? []).Where(row => row.At <= now)
            .OrderByDescending(row => row.At).ThenBy(row => row.Id, StringComparer.Ordinal).DistinctBy(row => row.ItemId).ToDictionary(row => row.ItemId);

        public IEnumerable<int> PriceIds() => Offers.SelectMany(offer => offer.Choices).SelectMany(choice =>
            (choice.ItemId is { } id && choice.BindType is (0 or 2) ? new[] { id } : Array.Empty<int>())
                .Concat(Receipt(choice)?.Materials.Select(item => item.ItemId) ?? []));

        public QuestRewardValues Value(IReadOnlyDictionary<int, RewardPrice> prices) => new(Character.Id, Character.Name.Value,
            [.. Offers.Select(offer => new RewardOfferValue(offer.Id, offer.QuestId, offer.QuestTitle, offer.At,
                [.. offer.Choices.OrderBy(choice => choice.Index).Select(choice => new RewardChoiceValue(choice,
                    Total(choice.VendorUnitCopper, choice.Quantity), Auction(choice, prices), Disenchant(choice, prices)))]))]);

        static RewardPrice? Auction(QuestRewardChoice choice, IReadOnlyDictionary<int, RewardPrice> prices) =>
            choice.BindType is (0 or 2) && choice.ItemId is { } id && prices.GetValueOrDefault(id) is { } quote &&
            Total(quote.Copper, choice.Quantity) is { } total ? quote with { Copper = total } : null;

        RewardPrice? Disenchant(QuestRewardChoice choice, IReadOnlyDictionary<int, RewardPrice> prices)
        {
            if (Receipt(choice) is not { } receipt) return null;
            var total = 0m;
            var oldestPrice = DateTimeOffset.MaxValue;
            foreach (var material in receipt.Materials)
            {
                if (prices.GetValueOrDefault(material.ItemId) is not { } price) return null;
                total += (decimal)material.Quantity * price.Copper;
                if (price.EvidenceAt < oldestPrice) oldestPrice = price.EvidenceAt;
            }
            return Total(total, choice.Quantity) is { } copper ? new(copper, oldestPrice, receipt.At) : null;
        }

        DisenchantReceipt? Receipt(QuestRewardChoice choice) => choice.ItemId is { } id ? _receipts.GetValueOrDefault(id) : null;
    }
}
