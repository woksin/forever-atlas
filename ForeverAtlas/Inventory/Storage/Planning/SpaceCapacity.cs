using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Storage.Capacity;

namespace ForeverAtlas.Inventory.Storage.Planning;

static class SpaceCapacity
{
    static readonly string[] _bagFamilies = ["general", "soul", "herb", "enchanting", "ammo", "other", "unknown"];

    internal static bool Current(DateTimeOffset? observedAt, DateTimeOffset now) =>
        observedAt <= now && Knowledge.Of(SectionCompleteness.Partial, observedAt, now) == Knowledge.Known;

    internal static IEnumerable<SlotPressure> Pressure(DatedStorageCapacity? bags, DateTimeOffset now, int threshold)
    {
        if (bags is null || !Current(bags.ObservedAt, now)) return [];
        var (total, free) = BagFamilies.GeneralBagSlots(bags.Slots.Containers);
        return total is > 0 && free is { } count && count <= threshold ? [new(count, total.Value)] : [];
    }

    internal static SpaceReading Bags(DatedStorageCapacity? observation, DateTimeOffset now)
    {
        var rows = Rows(observation, now).Where(row => row.Id != BagFamilies.Keyring).ToArray();
        var byFamily = rows.Where(row => row.Slots != 0).ToLookup(Family);
        var incomplete = !BagFamilies.CoversBags(rows) || byFamily["unknown"].Any();
        return Reading(observation, now, [.. _bagFamilies.Select(family => Sum(family, byFamily[family], incomplete, knownEmpty: !incomplete && family != "unknown"))]);
    }

    internal static SpaceReading Bank(DatedStorageCapacity? observation, DateTimeOffset now)
    {
        var rows = Rows(observation, now).Where(row => row.Slots != 0);
        return Reading(observation, now, [Sum("bank", rows, observation?.Slots.Complete != true)]);
    }

    internal static DateTimeOffset? ObservedBy(DateTimeOffset? observedAt, DateTimeOffset now) => observedAt <= now ? observedAt : null;

    static StorageContainerSlots[] Rows(DatedStorageCapacity? observation, DateTimeOffset now) =>
        observation is not null && !(observation.ObservedAt > now) ? observation.Slots.Containers : [];

    static SpaceReading Reading(DatedStorageCapacity? observation, DateTimeOffset now, FamilySlots[] slots)
    {
        var at = ObservedBy(observation?.ObservedAt, now);
        return new(at, Knowledge.Of(observation is null ? null : SectionCompleteness.Partial, at, now),
            observation is null || observation.ObservedAt > now ? null : observation.Source?.Value ?? "forever-atlas-addon", slots);
    }

    static FamilySlots Sum(string family, IEnumerable<StorageContainerSlots> containers, bool incomplete, bool knownEmpty = false)
    {
        var rows = containers.ToArray();
        if (rows.Length == 0) return new(family, knownEmpty ? 0 : null, knownEmpty ? 0 : null, false);
        int? total = rows.All(row => row.Slots.HasValue) ? rows.Sum(row => row.Slots) : null;
        int? free = rows.All(row => row.FreeSlots.HasValue) ? rows.Sum(row => row.FreeSlots) : null;
        return new(family, free, total, incomplete && (free.HasValue || total.HasValue));
    }

    static string Family(StorageContainerSlots row) => BagFamilies.Family(row) switch
    {
        0 => "general",
        4 => "soul",
        32 => "herb",
        64 => "enchanting",
        1 or 2 => "ammo",
        null => "unknown",
        _ => "other"
    };
}
