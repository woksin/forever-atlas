using System.Reactive.Linq;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.ItemCatalog.MerchantSightings;

public record MerchantItemOffer(
    string Vendor, string Zone, DateTimeOffset ObservedAt, string ObservedBy, long PriceCopper, int? BundleQuantity, int? Stock);

/// <summary>Historical purchase evidence, separate from the catalog's NPC sell value.</summary>
[ReadModel]
public record ItemMerchantSightings(WorkspaceId WorkspaceId, int ItemId, MerchantItemOffer? Latest, MerchantItemOffer? BuyFloor)
{
    public static ISubject<ItemMerchantSightings> MerchantSightingsForItem(WorkspaceId workspaceId, ItemKey itemId, IReadModels models)
    {
        var empty = new ItemMerchantSightings(workspaceId, itemId?.Value ?? 0, null, null);
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || itemId is null or { Value: <= 0 })
        {
            return Observable.Return(empty).AsLiveQuery();
        }

        return Observable.CombineLatest(
            models.Observe<WorkspaceContents>(row => row.Id == workspaceId),
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && !row.IsDemo),
            models.Observe<CharacterRecipeVendorSightings>(row => row.WorkspaceId == workspaceId),
            (workspaces, characters, sightings) => workspaces.Any(row => !row.IsDeleted && !row.IsDemo)
                ? Summarize(empty, characters, sightings)
                : empty)
            .AsLiveQuery();
    }

    static ItemMerchantSightings Summarize(ItemMerchantSightings empty, IEnumerable<CharacterDetail> characters,
        IEnumerable<CharacterRecipeVendorSightings> sightings)
    {
        var offers = sightings.Join(characters, row => row.Id, character => character.Id,
                (row, character) => (row.Evidence, ObservedBy: character.Name.Value))
            .SelectMany(row => OffersForItem(row.Evidence, row.ObservedBy, empty.ItemId))
            .OrderByDescending(offer => offer.ObservedAt)
            .ThenBy(offer => offer.Vendor, StringComparer.Ordinal)
            .ThenBy(offer => offer.Zone, StringComparer.Ordinal)
            .ThenBy(offer => offer.ObservedBy, StringComparer.Ordinal)
            .ThenBy(offer => offer.PriceCopper)
            .ThenBy(offer => offer.BundleQuantity)
            .ThenBy(offer => offer.Stock)
            .ToArray();

        var floor = offers.Where(offer => offer.BundleQuantity is > 0 && (offer.Stock is null || offer.Stock >= offer.BundleQuantity))
            .Aggregate((MerchantItemOffer?)null, (best, offer) => best is null || IsCheaper(offer, best) ? offer : best);
        return empty with { Latest = offers.FirstOrDefault(), BuyFloor = floor };
    }

    static IEnumerable<MerchantItemOffer> OffersForItem(ExportedRecipeVendorSightings evidence, string observedBy, int itemId) =>
        (evidence.Merchants ?? []).SelectMany(vendor => vendor.Items.Where(item => item.ItemId == itemId && !item.HasExtendedCost)
            .Select(item => new MerchantItemOffer(vendor.Vendor, vendor.Zone, vendor.At, observedBy,
                item.PriceCopper, item.BundleQuantity, item.Stock)));

    // Compare per-item prices exactly; both the imported bundle size and the copper charge are bounded by int.MaxValue.
    static bool IsCheaper(MerchantItemOffer offer, MerchantItemOffer best) =>
        offer.PriceCopper * best.BundleQuantity!.Value < best.PriceCopper * offer.BundleQuantity!.Value;
}
