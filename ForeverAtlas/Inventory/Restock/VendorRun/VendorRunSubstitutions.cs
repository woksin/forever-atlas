using System.Globalization;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Workshop.Crafting.VendorSightings;

namespace ForeverAtlas.Inventory.Restock.VendorRun;

public record VendorSubstitution(ConsumableNeed Need, int[] RoutableItems);

internal static class VendorRunSubstitutions
{
    internal static VendorSubstitution[] Options(ConsumableNeed[] needs, RecipeVendorSnapshot[] merchants, VendorRunNeed[] individual)
    {
        if (needs.Length == 0) return [];
        var canRoute = VendorRunRouting.CanRoute(merchants);
        var existing = individual.GroupBy(row => row.ItemId)
            .ToDictionary(group => group.Key, group => group.Sum(row => (decimal)row.RestockQuantity + row.WorkshopQuantity));
        bool Covers(int item, long quantity)
        {
            var total = existing.GetValueOrDefault(item) + quantity;
            return total <= VendorFloorQuote.MaxSafeCopper && canRoute(item, (long)total);
        }
        return [.. needs.Select(need => new VendorSubstitution(need, need.Shortfall is { } quantity && quantity > 0
            ? [.. need.Group.ItemIds.Where(item => Covers(item, quantity))] : []))];
    }

    // An explicit route choice is advisory and must still match the current group, item and known shortfall.
    internal static IEnumerable<VendorRunNeed> Confirmed(IEnumerable<VendorSubstitution> options, string? confirmed)
    {
        if (string.IsNullOrEmpty(confirmed) || confirmed.Length > ConsumableGroup.MaximumGroups * 205) yield break;
        var selections = confirmed.Split(',').ToHashSet(StringComparer.Ordinal);
        foreach (var option in options)
        {
            if (option.Need.Shortfall is not { } shortfall || shortfall <= 0) continue;
            var selected = option.RoutableItems.Where(item => selections.Contains(Token(option.Need, item, shortfall)))
                .Take(2).ToArray();
            if (selected.Length == 1) yield return new(selected[0], null, shortfall, 0);
        }
    }

    static string Token(ConsumableNeed need, int item, long quantity) =>
        string.Create(CultureInfo.InvariantCulture, $"{need.Group.Id.Value:D}:{item}:{quantity}:{need.Target}:") +
        string.Join(".", need.Group.ItemIds.Select(id => id.ToString(CultureInfo.InvariantCulture)));
}
