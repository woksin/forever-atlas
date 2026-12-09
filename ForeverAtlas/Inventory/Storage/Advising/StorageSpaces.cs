using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.Storage.Capacity;

namespace ForeverAtlas.Inventory.Storage.Advising;

static class StorageSpaces
{
    static readonly SourceName _ownAddon = new("forever-atlas-addon");

    internal static StorageSpace DescribeBags(ObservedSectionAge itemAge, DatedStorageCapacity? observation, DateTimeOffset now) =>
        Describe(itemAge, observation, now) with { GeneralPurpose = observation is null ? null : DescribeGeneralBags(observation, now) };

    internal static StorageSpace Describe(ObservedSectionAge itemAge, DatedStorageCapacity? observation, DateTimeOffset now)
    {
        if (observation is null) return new(itemAge, null, null, new(false, Knowledge.Unknown, null, null), []);
        var rows = observation.Slots.Containers;
        var (capacity, free, age) = DescribeSlots(rows, observation.Slots.Complete, observation.ObservedAt, now);
        var mainBankFree = rows.FirstOrDefault(row => row.Id == StorageCapacityObservation.MainBankId && row.Slots is null)?.FreeSlots;
        // Only the own addon supplied capacity before provenance was stored.
        return new(itemAge, capacity, free, age, SpecialContainers(rows), observation.Source ?? _ownAddon, mainBankFree)
        {
            Families = DescribeFamilies(rows)
        };
    }

    static StorageSlotObservation DescribeGeneralBags(DatedStorageCapacity observation, DateTimeOffset now)
    {
        var (total, free) = BagFamilies.GeneralBagSlots(observation.Slots.Containers);
        return DescribeSlots(total, free, observation.ObservedAt, now);
    }

    static StorageFamilySpace[] DescribeFamilies(StorageContainerSlots[] rows) =>
        [.. rows.Where(row => row.Slots is > 0)
            .GroupBy(row => (Keyring: row.Id == BagFamilies.Keyring, Family: BagFamilies.Family(row)))
            .OrderBy(group => group.Key.Keyring).ThenBy(group => group.Key.Family ?? uint.MaxValue)
            .Select(group => new StorageFamilySpace(Family: group.Key.Family, Keyring: group.Key.Keyring,
                Capacity: group.Sum(row => row.Slots!.Value),
                FreeSlots: group.All(row => row.FreeSlots.HasValue) ? group.Sum(row => row.FreeSlots) : null))];

    static StorageSlotObservation DescribeSlots(int? total, int? free, DateTimeOffset? observedAt, DateTimeOffset now)
    {
        var completeness = free.HasValue ? SectionCompleteness.Complete : SectionCompleteness.Partial;
        return new(total, free, new(true, Knowledge.Of(completeness, observedAt, now), completeness, observedAt));
    }

    static StorageSlotObservation DescribeSlots(StorageContainerSlots[] rows, bool coversSlots, DateTimeOffset? observedAt, DateTimeOffset now)
    {
        var total = coversSlots && rows.All(row => row.Slots.HasValue) ? rows.Sum(row => row.Slots) : null;
        var free = total.HasValue && rows.All(row => row.FreeSlots.HasValue) ? rows.Sum(row => row.FreeSlots) : null;
        return DescribeSlots(total, free, observedAt, now);
    }

    static StorageSpecialContainer[] SpecialContainers(StorageContainerSlots[] rows) =>
        [.. rows.Where(row => row.Slots.HasValue && (row.BagSubclass is > 0 || row.Id == BagFamilies.Keyring))
            .OrderBy(row => row.Id).Select(row => new StorageSpecialContainer(row.Id, row.BagSubclass, row.Slots.GetValueOrDefault(), row.FreeSlots))];
}

record StorageSlotObservation(int? TotalSlots, int? FreeSlots, ObservedSectionAge Age);
