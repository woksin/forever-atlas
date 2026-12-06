using System.Globalization;
using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Watchlist.GroupOverview;

/// <summary>Range of latest unit asks across distinct group members, kept separate by source and evidence label.</summary>
public record WatchlistAskRange(ProviderId ProviderId, string FactType, bool IsFixture, string LowCopper, string HighCopper,
    int PricedItems, DateTimeOffset OldestObservedAt, DateTimeOffset NewestObservedAt);

[ReadModel]
public record WatchlistGroupSummary(Guid Id, string Name, int WatchedItems, long? HeldCount, bool HoldingsComplete, WatchlistAskRange[] Asks)
{
    public static ISubject<IEnumerable<WatchlistGroupSummary>> WatchlistGroupSummariesInMarket(
        WorkspaceId workspaceId, MarketKey marketKey, IReadModels models, ScreenerPriceView prices) =>
        Observable.CombineLatest(
            WatchlistGroups.ObserveInWorkspace(workspaceId, models),
            WatchlistEntry.WatchlistInMarket(workspaceId, marketKey, models),
            ScreenerPrice.ScreenerPricesInWorkspace(workspaceId, marketKey, models, prices),
            models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null && character.ArchivedAt == null),
            (books, watched, evidence, roster) => Summaries(books.FirstOrDefault()?.Groups ?? [], watched, evidence,
                roster.Where(character => OwnAuction.MarketOf(character) == marketKey)))
        .AsLiveQuery();

    static IEnumerable<WatchlistGroupSummary> Summaries(WatchlistGroup[] groups, IEnumerable<WatchlistEntry> watched,
        IEnumerable<ScreenerPrice> evidence, IEnumerable<CharacterDetail> roster)
    {
        var members = watched.SelectMany(entry => (entry.Organization?.GroupIds ?? []).Select(id => (Id: id, entry.ItemId))).ToLookup(entry => entry.Id);
        var items = members.SelectMany(group => group).Select(entry => entry.ItemId).ToHashSet();
        var prices = evidence.Where(price => items.Contains(price.ItemId)).ToLookup(price => price.ItemId);
        var sections = roster.SelectMany(character => new[] { character.Bags, character.Bank }).ToArray();
        var observed = sections.OfType<InventorySection>().Where(section => section is { Items: not null, ObservedAt: not null, Completeness: not SectionCompleteness.Unknown }).ToArray();
        var complete = observed.Length > 0 && observed.Length == sections.Length && observed.All(section => section.Completeness == SectionCompleteness.Complete);
        var held = observed.SelectMany(section => section.Items!).Where(item => items.Contains(item.ItemId) && item.Quantity > 0)
            .GroupBy(item => item.ItemId).ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Quantity));
        return [.. groups.OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase).Select(group =>
        {
            var ids = members[group.Id].Select(entry => entry.ItemId).ToArray();
            var ranges = ids.SelectMany(id => prices[id])
                .GroupBy(price => (price.ProviderId, price.FactType, price.IsFixture))
                .OrderBy(bucket => bucket.Key.ProviderId.Value, StringComparer.Ordinal).ThenBy(bucket => bucket.Key.FactType, StringComparer.Ordinal)
                .Select(Range).OfType<WatchlistAskRange>().ToArray();
            var total = ids.Sum(id => held.GetValueOrDefault(id));
            var holdingsComplete = ids.Length == 0 || complete;
            return new WatchlistGroupSummary(group.Id, group.Name, ids.Length,
                holdingsComplete || total > 0 ? total : null, holdingsComplete, ranges);
        })];
    }

    static WatchlistAskRange? Range(IGrouping<(ProviderId ProviderId, string FactType, bool IsFixture), ScreenerPrice> bucket)
    {
        var latest = bucket.GroupBy(price => price.ItemId).Select(item => item.MaxBy(price => price.ObservedAt)!)
            .Where(price => price.AskCopper is > 0).ToArray();
        return latest.Length == 0 ? null : new(bucket.Key.ProviderId, bucket.Key.FactType, bucket.Key.IsFixture,
            latest.Min(price => price.AskCopper!.Value).ToString(CultureInfo.InvariantCulture),
            latest.Max(price => price.AskCopper!.Value).ToString(CultureInfo.InvariantCulture), latest.Length,
            latest.Min(price => price.ObservedAt), latest.Max(price => price.ObservedAt));
    }
}
