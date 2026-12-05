using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.Storage.Capacity;

namespace ForeverAtlas.Inventory.Storage.Advising;

static class StorageSpaces
{
    const int Keyring = -2;

    internal static StorageSpace Describe(ObservedSectionAge itemAge, DatedStorageCapacity? observation, DateTimeOffset now)
    {
        if (observation is null) return new(itemAge, null, null, new(false, Knowledge.Unknown, null, null), []);
        var rows = observation.Slots.Containers;
        int? capacity = observation.Slots.Complete ? rows.Sum(row => row.Slots) : null;
        int? free = observation.Slots.Complete && rows.All(row => row.FreeSlots.HasValue) ? rows.Sum(row => row.FreeSlots.GetValueOrDefault()) : null;
        var completeness = free.HasValue ? SectionCompleteness.Complete : SectionCompleteness.Partial;
        var age = new ObservedSectionAge(true, Knowledge.Of(completeness, observation.ObservedAt, now), completeness, observation.ObservedAt);
        StorageSpecialContainer[] special = [.. rows.Where(row => row.BagSubclass is > 0 || row.Id == Keyring)
            .OrderBy(row => row.Id).Select(row => new StorageSpecialContainer(row.Id, row.BagSubclass, row.Slots, row.FreeSlots))];
        return new(itemAge, capacity, free, age, special);
    }
}
