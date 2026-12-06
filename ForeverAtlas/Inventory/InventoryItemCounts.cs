using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Inventory;

/// <summary>Counts by base item ID in one observed section, before any availability deductions.</summary>
internal static class InventoryItemCounts
{
    internal static Dictionary<int, long> Positive(IEnumerable<ObservedItem> items) =>
        Positive(items.Select(item => (item.ItemId, item.Quantity)));

    internal static Dictionary<int, long> Positive(IEnumerable<(int ItemId, int Quantity)> items) => items
        .Where(item => item.ItemId > 0 && item.Quantity > 0)
        .GroupBy(item => item.ItemId)
        .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Quantity));
}
