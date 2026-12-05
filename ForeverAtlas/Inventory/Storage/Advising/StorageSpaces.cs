using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.Storage.Capacity;

namespace ForeverAtlas.Inventory.Storage.Advising;

static class StorageSpaces
{
    const int Keyring = -2;
    static readonly SourceName _ownAddon = new("forever-atlas-addon");

    internal static StorageSpace Describe(ObservedSectionAge itemAge, DatedStorageCapacity? observation, DateTimeOffset now)
    {
        if (observation is null) return new(itemAge, null, null, new(false, Knowledge.Unknown, null, null), []);
        var rows = observation.Slots.Containers;
        int? capacity = observation.Slots.Complete && rows.All(row => row.Slots.HasValue) ? rows.Sum(row => row.Slots) : null;
        int? free = capacity.HasValue && rows.All(row => row.FreeSlots.HasValue) ? rows.Sum(row => row.FreeSlots) : null;
        var completeness = free.HasValue ? SectionCompleteness.Complete : SectionCompleteness.Partial;
        var age = new ObservedSectionAge(true, Knowledge.Of(completeness, observation.ObservedAt, now), completeness, observation.ObservedAt);
        var mainBankFree = rows.FirstOrDefault(row => row.Id == StorageCapacityObservation.MainBankId && row.Slots is null)?.FreeSlots;
        // Only the own addon supplied capacity before provenance was stored.
        return new(itemAge, capacity, free, age, SpecialContainers(rows), observation.Source ?? _ownAddon, mainBankFree);
    }

    static StorageSpecialContainer[] SpecialContainers(StorageContainerSlots[] rows) =>
        [.. rows.Where(row => row.Slots.HasValue && (row.BagSubclass is > 0 || row.Id == Keyring))
            .OrderBy(row => row.Id).Select(row => new StorageSpecialContainer(row.Id, row.BagSubclass, row.Slots.GetValueOrDefault(), row.FreeSlots))];
}
