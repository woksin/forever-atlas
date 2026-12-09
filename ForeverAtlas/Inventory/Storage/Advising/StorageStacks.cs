using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.MailRouting;

namespace ForeverAtlas.Inventory.Storage.Advising;

static class StorageStacks
{
    internal static IEnumerable<PartialStorageStack> Partials(StorageHolder holder, IReadOnlyDictionary<int, ItemInfoObservation> catalog) =>
        In(holder.Character.Bags, holder.Stock.Bags, catalog)
            .Select(stack => new PartialStorageStack(holder.Character, stack.ItemId, InventoryLocation.Bags, stack.Container))
            .Concat(In(holder.Character.Bank, holder.Stock.Bank, catalog)
                .Select(stack => new PartialStorageStack(holder.Character, stack.ItemId, InventoryLocation.Bank, stack.Container)));

    static IEnumerable<(int ItemId, string Container)> In(InventorySection? section, ObservedContainer stock,
        IReadOnlyDictionary<int, ItemInfoObservation> catalog)
    {
        if (!stock.Age.IsObserved || section?.Items is not { } items) yield break;

        foreach (var group in items.Where(item => item.Quantity > 0).GroupBy(item => item.ItemId))
        {
            // Later sent mail changes the observed count, but does not tell us which slot it came from.
            if (group.Sum(item => (long)item.Quantity) != stock.Quantities.GetValueOrDefault(group.Key)) continue;
            var max = catalog.GetValueOrDefault(group.Key)?.StackSize;
            foreach (var container in PartialContainers(group, max)) yield return (group.Key, container);
        }
    }

    static IEnumerable<string> PartialContainers(IEnumerable<ObservedItem> items, int? max) =>
        max is > 1
            ? items.Where(item => item.Quantity < max.Value).DistinctBy(item => item.Location)
                .Select(item => ContainerOf(item.Location)).OfType<string>()
            : [];

    // The addon and these adapters identify individual stack rows. Alts Forever aggregates by item ID;
    // an aggregate (or an unrecognized location) is never evidence of an individual partial stack.
    static string? ContainerOf(string location) => SlotOf(location)?.Container;

    internal static (string Container, int Slot)? SlotOf(string location)
    {
        var parts = location.Split(':');
        if (!int.TryParse(parts[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var slot) || slot <= 0) return null;
        if (parts is ["datastore", "bank-main", _]) return ("main", slot);

        return int.TryParse(ContainerIndex(parts), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var index)
            ? (index.ToString(CultureInfo.InvariantCulture), slot) : null;
    }

    static string? ContainerIndex(string[] parts) => parts switch
    {
        ["bag" or "bank", var bag, _] => bag,
        ["bagsync" or "syndicator", "bags" or "bank", var bag, _] => bag,
        ["datastore", var bag, _] when bag.StartsWith("bag-", StringComparison.Ordinal) => bag[4..],
        ["datastore", var bag, _] when bag.StartsWith("bank-", StringComparison.Ordinal) => bag[5..],
        _ => null
    };
}

sealed record PartialStorageStack(CharacterDetail Character, int ItemId, string Location, string Container);
