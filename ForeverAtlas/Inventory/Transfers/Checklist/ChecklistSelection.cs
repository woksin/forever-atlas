namespace ForeverAtlas.Inventory.Transfers.Checklist;

/// <summary>Maximize covered units, then minimize distinct sender steps for one item.</summary>
internal static class ChecklistSelection
{
    internal static TransferChecklistStep[] Choose(IEnumerable<ChecklistOffer> offers, int slots, long limit, int? stackSize)
    {
        if (limit <= 0 || slots <= 0) return [];
        // The existing guard only knows a single unit fits a single slot when stack size is missing.
        var sources = offers.Select(offer => offer with { Quantity = Math.Min(offer.Quantity, stackSize.HasValue ? limit : 1) })
            .OrderByDescending(offer => offer.Quantity).ThenByDescending(offer => offer.InBags)
            .ThenBy(offer => offer.Name, StringComparer.Ordinal).ThenBy(offer => offer.Id.Value)
            .Take(slots).ToArray();
        var size = stackSize ?? 1;
        var target = Allocate(sources, sources.Length, slots, size, limit).Sum(pick => pick.Quantity);
        var count = MinimumSenders(sources, slots, size, target);
        return [.. Allocate(sources, count, slots, size, target).Select(pick => pick.Offer.Step(pick.Quantity))];
    }

    static int MinimumSenders(ChecklistOffer[] sources, int slots, int size, long target)
    {
        // At any fixed slot cost a larger offer can replace a smaller offer. The largest k offers
        // therefore give the best coverage possible with k senders. Find the shortest such prefix.
        var low = 0;
        var high = sources.Length;
        while (low < high)
        {
            var mid = low + (high - low) / 2;
            if (Allocate(sources, mid, slots, size, target).Sum(pick => pick.Quantity) == target) high = mid;
            else low = mid + 1;
        }
        return low;
    }

    static IEnumerable<(ChecklistOffer Offer, long Quantity)> Allocate(ChecklistOffer[] sources, int count, int slots, int size, long limit)
    {
        var prefix = sources.Take(count).ToArray();
        var units = new long[count];
        // Every sender has zero or more full stacks, then at most one partial stack. Fill slots with
        // the most units first; a partial is only used after all full stacks for that sender fit.
        for (var index = 0; index < count && slots > 0 && limit > 0; index++)
        {
            var full = Math.Min(slots, prefix[index].Quantity / size);
            var take = Math.Min(limit, full * size);
            units[index] = take;
            slots -= (int)((take + size - 1) / size);
            limit -= take;
        }
        var partials = Enumerable.Range(0, count).Where(index => prefix[index].Quantity % size != 0)
            .OrderByDescending(index => prefix[index].Quantity % size);
        foreach (var index in partials.Take(slots))
        {
            if (limit <= 0) break;
            var take = Math.Min(limit, prefix[index].Quantity % size);
            units[index] += take;
            limit -= take;
        }
        return Enumerable.Range(0, count).Where(index => units[index] > 0).Select(index => (prefix[index], units[index]));
    }
}
