using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Watchlist.GroupSuggestions;

[ReadModel]
public record WatchlistGroupSuggestion(int ItemId, bool Wanted, bool Restock, bool PlanInput)
{
    public static ISubject<IEnumerable<WatchlistGroupSuggestion>> WatchlistGroupSuggestionsInMarket(
        WorkspaceId workspaceId, MarketKey marketKey, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<WantedList>(list => list.Id == workspaceId),
            RestockProfile.RestockProfilesInWorkspace(workspaceId, models),
            SavedPlan.SavedPlansInWorkspace(workspaceId, models),
            models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null && character.ArchivedAt == null),
            (lists, profiles, plans, roster) => Suggestions(marketKey, lists.FirstOrDefault()?.Items ?? [], profiles, plans, roster))
        .AsLiveQuery();

    static IEnumerable<WatchlistGroupSuggestion> Suggestions(MarketKey market, WantedItem[] wanted,
        IEnumerable<RestockProfile> profiles, IEnumerable<SavedPlan> plans, IEnumerable<CharacterDetail> roster)
    {
        var owners = roster.Where(character => OwnAuction.MarketOf(character) == market).Select(character => character.Id).ToHashSet();
        var wantedIds = wanted.Where(item => owners.Contains(item.OwnerId)).Select(item => item.ItemId).ToHashSet();
        var restockIds = profiles.Where(profile => owners.Contains(profile.CharacterId)).SelectMany(profile => profile.Items).Select(item => item.ItemId).ToHashSet();
        var planIds = plans.Where(plan => plan.Snapshot.Inputs.MarketKey == market.Value).SelectMany(plan => PlanNeeds.ReagentsNeeded(plan).Reagents.Keys).ToHashSet();
        return [.. wantedIds.Union(restockIds).Union(planIds).Where(id => id > 0).Order().Select(id =>
            new WatchlistGroupSuggestion(id, wantedIds.Contains(id), restockIds.Contains(id), planIds.Contains(id)))];
    }
}
