using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.Storage.Capacity;

namespace ForeverAtlas.Inventory.Storage.Advising;

static class StorageSpaces
{
    const int Keyring = -2;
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
        return new(itemAge, capacity, free, age, SpecialContainers(rows), observation.Source ?? _ownAddon, mainBankFree);
    }

    static StorageSlotObservation DescribeGeneralBags(DatedStorageCapacity observation, DateTimeOffset now)
    {
        // The whole-section flag can be partial due to missing keyring evidence. Check bag coverage directly.
        var bags = observation.Slots.Containers.Where(row => row.Id is >= 0 and <= 4).ToArray();
        var coversBags = bags.Length == 5 && bags.DistinctBy(row => row.Id).Count() == 5;
        var general = bags.Where(row => row.BagSubclass is null or 0).ToArray();
        return DescribeSlots(general, coversBags, observation.ObservedAt, now);
    }

    static StorageSlotObservation DescribeSlots(StorageContainerSlots[] rows, bool coversSlots, DateTimeOffset? observedAt, DateTimeOffset now)
    {
        var total = coversSlots && rows.All(row => row.Slots.HasValue) ? rows.Sum(row => row.Slots) : null;
        var free = total.HasValue && rows.All(row => row.FreeSlots.HasValue) ? rows.Sum(row => row.FreeSlots) : null;
        var completeness = free.HasValue ? SectionCompleteness.Complete : SectionCompleteness.Partial;
        return new(total, free, new(true, Knowledge.Of(completeness, observedAt, now), completeness, observedAt));
    }

    static StorageSpecialContainer[] SpecialContainers(StorageContainerSlots[] rows) =>
        [.. rows.Where(row => row.Slots.HasValue && (row.BagSubclass is > 0 || row.Id == Keyring))
            .OrderBy(row => row.Id).Select(row => new StorageSpecialContainer(row.Id, row.BagSubclass, row.Slots.GetValueOrDefault(), row.FreeSlots))];
}

record StorageSlotObservation(int? TotalSlots, int? FreeSlots, ObservedSectionAge Age);
