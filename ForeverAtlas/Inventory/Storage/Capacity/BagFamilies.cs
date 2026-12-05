using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Inventory.Storage.Capacity;

internal static class BagFamilies
{
    internal const int Keyring = -2;

    // Backpack and main bank have a built-in purpose. Legacy subclass zero identifies unrestricted bags.
    internal static uint? Family(StorageContainerSlots row) => row.Id == Keyring ? null :
        row.BagFamily ?? (row.Id is 0 or StorageCapacityObservation.MainBankId || row.BagSubclass == 0 ? 0u : null);

    internal static bool IsGeneral(StorageContainerSlots row) => Family(row) == 0;

    internal static bool CoversBags(StorageContainerSlots[] rows) =>
        rows.Where(row => row.Id is >= 0 and <= 4).DistinctBy(row => row.Id).Count() == 5;

    internal static (int? Total, int? Free) GeneralBagSlots(StorageContainerSlots[] rows)
    {
        // A partial flag may only indicate missing keyring evidence; check ordinary bag coverage separately.
        if (!CoversBags(rows)) return (null, null);
        var bags = rows.Where(row => row.Id is >= 0 and <= 4 && row.Slots != 0).ToArray();
        var general = bags.Where(IsGeneral).ToArray();
        int? total = bags.Any(IsUnknown) || general.Any(row => row.Slots is null)
            ? null : general.Sum(row => row.Slots);
        return (total, GeneralFree(bags));
    }

    internal static int? GeneralFree(IEnumerable<StorageContainerSlots> rows)
    {
        var relevant = rows.Where(row => row.Id != Keyring && row.Slots != 0).ToArray();
        var general = relevant.Where(IsGeneral).ToArray();
        // An unknown family's zero free slots have no effect, but any unclassified room makes the total unknown.
        return relevant.All(row => !IsUnknown(row) || row.FreeSlots == 0) && general.All(row => row.FreeSlots.HasValue)
            ? general.Sum(row => row.FreeSlots) : null;
    }

    // A positive legacy subclass indicates specialty space without identifying a family mask.
    static bool IsUnknown(StorageContainerSlots row) => Family(row) is null && row.BagSubclass is not > 0;
}
