using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Workshop.Crafting.VendorSightings;

namespace ForeverAtlas.Inventory.Restock.VendorRun;

internal static class VendorRunRouting
{
    internal static (VendorRunStop[] Stops, int UnroutedItemCount) MakeStops(IEnumerable<VendorRunNeed> needs, IEnumerable<RecipeVendorSnapshot> vendors)
    {
        var offers = Offers(vendors);
        var routed = new List<(RecipeVendorSnapshot Vendor, VendorRunItem Item)>();
        var unrouted = 0;
        foreach (var need in needs.GroupBy(row => row.ItemId).OrderBy(group => group.Key))
        {
            var restock = need.Sum(row => (decimal)row.RestockQuantity);
            var workshop = need.Sum(row => (decimal)row.WorkshopQuantity);
            if (restock + workshop > VendorFloorQuote.MaxSafeCopper)
            {
                unrouted++;
                continue;
            }

            var quantity = (long)(restock + workshop);
            var best = BestOffer(offers[need.Key], quantity);
            if (best.Quote is not { } quote)
            {
                unrouted++;
                continue;
            }

            routed.Add((best.Vendor, new(need.Key, best.Item.Name ?? need.First().Name, (long)restock, (long)workshop, quote.Units, quote.Cost)));
        }
        return ([.. routed.GroupBy(row => row.Vendor).Select(group => new VendorRunStop(group.Key.Vendor, group.Key.Zone,
            group.Key.Position, group.Key.At, [.. group.Select(row => row.Item)]))], unrouted);
    }

    internal static Func<int, long, bool> CanRoute(IEnumerable<RecipeVendorSnapshot> vendors)
    {
        var offers = Offers(vendors);
        return (item, quantity) => BestOffer(offers[item], quantity).Quote is not null;
    }

    internal static ILookup<int, (RecipeVendorSnapshot Vendor, RecipeVendorItem Item)> Offers(IEnumerable<RecipeVendorSnapshot> vendors) =>
        vendors.SelectMany(vendor => vendor.Items.Where(item => !item.HasExtendedCost && item.Stock != 0)
            .Select(item => (Vendor: vendor, Item: item))).ToLookup(offer => offer.Item.ItemId);

    internal static (RecipeVendorSnapshot Vendor, RecipeVendorItem Item, (long Units, long? Cost)? Quote) BestOffer(
        IEnumerable<(RecipeVendorSnapshot Vendor, RecipeVendorItem Item)> offers, long quantity) =>
        offers.Select(offer => (offer.Vendor, offer.Item, Quote: Quote(offer.Item, quantity)))
            .Where(offer => offer.Quote.HasValue)
            .OrderBy(offer => offer.Quote.GetValueOrDefault().Cost ?? long.MaxValue)
            .ThenBy(offer => offer.Vendor.Position is null)
            .ThenByDescending(offer => offer.Vendor.At)
            .ThenBy(offer => offer.Vendor.Vendor, StringComparer.Ordinal)
            .ThenBy(offer => offer.Vendor.Zone, StringComparer.Ordinal)
            .FirstOrDefault();

    static (long Units, long? Cost)? Quote(RecipeVendorItem item, long needed)
    {
        // Legacy sightings recorded the charge but not the pack size. Do not present it as a unit price.
        if (item.BundleQuantity is not { } bundle)
            return item.Stock is { } stock && stock < needed ? null : (needed, null);

        var bundles = (needed + bundle - 1) / bundle;
        var units = bundles * bundle;
        if (units > Math.Min(VendorFloorQuote.MaxSafeCopper, (long?)item.Stock ?? long.MaxValue)) return null;
        return (units, item.PriceCopper <= VendorFloorQuote.MaxSafeCopper / bundles ? bundles * item.PriceCopper : null);
    }

    internal static VendorRunStop[] Order(IEnumerable<VendorRunStop> stops, string? faction)
    {
        var stable = stops.OrderBy(stop => stop.Vendor, StringComparer.Ordinal).ThenBy(stop => stop.Zone, StringComparer.Ordinal).ToArray();
        var zones = stable.Where(stop => stop.Position is not null).GroupBy(stop => stop.Position!.MapId)
            .OrderBy(zone => IsHomeCity(zone.Key, faction) ? 0 : 1).ThenBy(zone => zone.Key);
        // Within a map, start at the first vendor by name, then pick the nearest remaining pin. No travel times are inferred.
        return [.. zones.SelectMany(Nearest), .. stable.Where(stop => stop.Position is null)];
    }

    static IEnumerable<VendorRunStop> Nearest(IEnumerable<VendorRunStop> stops)
    {
        var remaining = stops.ToList();
        var next = remaining[0];
        while (remaining.Count > 0)
        {
            yield return next;
            remaining.Remove(next);
            if (remaining.Count > 0) next = remaining.MinBy(stop => Distance(next.Position!, stop.Position!))!;
        }
    }

    static double Distance(MerchantPosition from, MerchantPosition to) =>
        (from.X - to.X) * (from.X - to.X) + (from.Y - to.Y) * (from.Y - to.Y);

    // Standard Classic capital UI map IDs. An unrecognized map/faction receives no capital preference.
    static bool IsHomeCity(int mapId, string? faction) => faction switch
    {
        "Alliance" => mapId is 1453 or 1455 or 1457, // Stormwind, Ironforge, Darnassus
        "Horde" => mapId is 1454 or 1456 or 1458, // Orgrimmar, Thunder Bluff, Undercity
        _ => false
    };
}
