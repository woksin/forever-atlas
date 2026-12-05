using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Storage.Capacity;

namespace ForeverAtlas.Inventory.MailRouting.Planning;

static class MailCapacity
{
    internal static MailPlan Assess(MailPlan plan, IEnumerable<CharacterStorageCapacity> capacities, IEnumerable<ItemInfo> items, DateTimeOffset now)
    {
        var destinations = plan.Sources.SelectMany(source => source.Lines)
            .Where(line => line.Status == MailLineStatus.Ready)
            .GroupBy(line => (line.DestinationId, line.DestinationName))
            .OrderBy(group => group.Key.DestinationName, StringComparer.Ordinal)
            .ThenBy(group => group.Key.DestinationId.Value);
        var capacitiesById = capacities.ToDictionary(capacity => capacity.Id);
        var stackSizes = items.ToDictionary(item => item.Observation.ItemId, item => item.Observation.StackSize);
        return plan with
        {
            DestinationCapacity = [.. destinations.Select(group =>
            {
                var (id, name) = group.Key;
                var capacity = capacitiesById.GetValueOrDefault(id);
                var bags = Space(capacity?.Bags, InventoryContainer.Bags, now);
                var bank = Space(capacity?.Bank, InventoryContainer.Bank, now);
                var demand = Estimate(group, stackSizes);
                return new MailDestinationCapacity(id, name, demand.IsComplete ? demand.Minimum : null, bags, bank,
                    Judge(demand, CurrentFree(bags), CurrentFree(bank)));
            })]
        };
    }

    static (long Minimum, bool IsComplete) Estimate(IEnumerable<MailPlanLine> lines, Dictionary<int, int?> stackSizes)
    {
        long minimum = 0;
        var complete = true;
        // Count stacks per sender line: do not assume they merge with other lines or occupied destination slots.
        foreach (var line in lines)
        {
            if (stackSizes.GetValueOrDefault(line.ItemId) is int size && size > 0)
            {
                minimum += 1 + (line.Quantity - 1) / size;
            }
            else
            {
                minimum++;
                complete &= line.Quantity == 1;
            }
        }

        return (minimum, complete);
    }

    static MailCapacitySpace Space(DatedStorageCapacity? observation, InventoryContainer section, DateTimeOffset now)
    {
        if (observation is null) return new(null, null, Knowledge.Unknown);

        var isBank = section == InventoryContainer.Bank;
        var rows = isBank ? observation.Slots.Containers : observation.Slots.Containers.Where(row => row.Id >= 0).ToArray();
        // Import validates unique container IDs. A bag section may be partial solely due to an unobserved keyring.
        var coversContainers = isBank ? observation.Slots.Complete : rows.Length == 5;
        var free = coversContainers ? GeneralFree(rows) : null;
        var partialMainBank = isBank && free is null
            ? rows.FirstOrDefault(row => row.Id == StorageCapacityObservation.MainBankId)?.FreeSlots
            : null;
        var observedAt = observation.ObservedAt <= now ? observation.ObservedAt : null;
        return new(free, observedAt, Knowledge.Of(SectionCompleteness.Partial, observedAt, now), partialMainBank);
    }

    static int? GeneralFree(IEnumerable<StorageContainerSlots> rows)
    {
        var general = rows.Where(row => (row.BagSubclass is null or 0) && row.Slots != 0).ToArray();
        // Backpack and main bank have no subclass. An equipped bag without a reported type might be restricted.
        return general.All(row => row.FreeSlots is not null && (row.Id <= 0 || row.BagSubclass == 0 || row.FreeSlots == 0))
            ? general.Sum(row => row.FreeSlots)
            : null;
    }

    static int? CurrentFree(MailCapacitySpace space) => space.Knowledge == Knowledge.Known ? space.FreeSlots : null;

    static MailCapacityStatus Judge((long Minimum, bool IsComplete) demand, int? bags, int? bank)
    {
        if (bags is not { } bagFree) return MailCapacityStatus.Unknown;
        if (bagFree >= demand.Minimum) return demand.IsComplete ? MailCapacityStatus.FitsBags : MailCapacityStatus.Unknown;
        if (bank is not { } bankFree) return MailCapacityStatus.BagsShort;
        if (bagFree + bankFree < demand.Minimum) return MailCapacityStatus.StorageShort;
        return demand.IsComplete ? MailCapacityStatus.NeedsBank : MailCapacityStatus.BagsShort;
    }
}
