using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.TradeChat.Stacks;

public record TradeChatAsk(long LowCopper, long HighCopper, DateTimeOffset OldestObservedAt);

public record TradeChatStack(string Key, int ItemId, int Quantity, string Character, string Location,
    DateTimeOffset? ObservedAt, bool? Bound, TradeChatAsk? OwnAsk);

[ReadModel]
public record TradeChatStock(WorkspaceId WorkspaceId, TradeChatStack[] Stacks)
{
    public static ISubject<IEnumerable<TradeChatStock>> TradeChatStocksInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<CharacterDetail>(owner => owner.WorkspaceId == workspaceId && owner.RetiredAt == null && !owner.IsDemo),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (owners, _) => new[] { new TradeChatStock(workspaceId, Build(owners, clock.GetUtcNow())) }.AsEnumerable()).AsLiveQuery();

    static TradeChatStack[] Build(IEnumerable<CharacterDetail> owners, DateTimeOffset now)
    {
        var characters = owners.ToArray();
        var asks = characters.SelectMany(OwnAuction.ListingsOf).Where(ask => ask.MarketKey is not null &&
            ask.UnitBuyoutCopper is >= 1 && ask.ObservedAt is { } at &&
            AuctionComparisonRules.IsRecent(at, now) && (ask.ExpiresAt is null || ask.ExpiresAt > now))
            .GroupBy(ask => (Market: ask.MarketKey!, ask.ItemId))
            .ToDictionary(group => group.Key, group => new TradeChatAsk(
                (long)Math.Floor(group.Min(ask => ask.UnitBuyoutCopper!.Value)),
                (long)Math.Ceiling(group.Max(ask => ask.UnitBuyoutCopper!.Value)), group.Min(ask => ask.ObservedAt!.Value)));
        return [.. characters.OrderBy(owner => owner.Name.Value, StringComparer.Ordinal).ThenBy(owner => owner.Id.Value)
            .SelectMany(owner => StacksFor(owner, asks))];
    }

    static IEnumerable<TradeChatStack> StacksFor(CharacterDetail owner, Dictionary<(MarketKey, int), TradeChatAsk> asks)
    {
        var market = OwnAuction.MarketOf(owner);
        foreach (var (location, section) in new[] { (InventoryLocation.Bags, owner.Bags), (InventoryLocation.Bank, owner.Bank) })
        {
            if (section?.Items is not { } items || section.Completeness == SectionCompleteness.Unknown) continue;
            var index = 0;
            foreach (var item in items)
            {
                index++;
                if (item.ItemId <= 0 || item.Quantity <= 0) continue;
                yield return new(FormattableString.Invariant($"{owner.Id.Value:N}:{location}:{section.ObservedAt?.UtcTicks}:{index}:{item.ItemId}:{item.Quantity}"),
                    item.ItemId, item.Quantity, owner.Name.Value, location, section.ObservedAt, item.Bound,
                    market is null ? null : asks.GetValueOrDefault((market, item.ItemId)));
            }
        }
    }
}
