using System.Reactive.Linq;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog.VendorFloor;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Sources;

/// <summary>Personal evidence stays in the workspace and is never an auction market quote.</summary>
internal record WorkspacePriceEvidence(OwnListing[] Listings, ObservedVendorFloor[] Floors)
{
    internal const string OwnListings = "own-auction-observations";
    internal const string VendorCatalog = "observed-item-catalog";

    static readonly WorkspacePriceEvidence _empty = new([], []);

    internal static IObservable<WorkspacePriceEvidence> Observe(WorkspaceId? workspaceId, MarketKey? marketKey, int? itemId, IReadModels rm)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
        {
            return Observable.Return(_empty);
        }

        return rm.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId && !workspace.IsDeleted)
            .Select(workspaces => workspaces.Any()).DistinctUntilChanged()
            .Select(active => active ? ObserveActive(workspaceId, marketKey, itemId, rm) : Observable.Return(_empty)).Switch();
    }

    internal IEnumerable<OwnListing> PricedListings(DateTimeOffset now) => Listings.Where(listing =>
        listing.UnitBuyoutCopper is > 0 && (listing.ExpiresAt is null || listing.ExpiresAt > now));

    static IObservable<WorkspacePriceEvidence> ObserveActive(WorkspaceId workspaceId, MarketKey? marketKey, int? itemId, IReadModels rm)
    {
        var floors = itemId is { } item ? ObservedVendorFloor.ObserveItem(workspaceId, item, rm) : ObservedVendorFloor.Observe(workspaceId, rm);
        var listings = marketKey is null || marketKey == MarketKey.NotSet
            ? Observable.Return(Array.Empty<OwnListing>())
            : rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId)
                .Select(characters => characters.SelectMany(OwnAuction.ListingsOf)
                    .Where(listing => !listing.IsDemo && listing.MarketKey == marketKey && (itemId is null || listing.ItemId == itemId)).ToArray());
        return Observable.CombineLatest(listings, floors, (own, vendor) => new WorkspacePriceEvidence(own, [.. vendor]));
    }
}
