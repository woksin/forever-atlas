using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Progression.Quests.ItemNeeds;

namespace ForeverAtlas.Inventory.Storage.Advising;

static class StorageAdvice
{
    const int PoorQuality = 0;
    const long MaxSafeCopper = 9_007_199_254_740_991L;

    internal static StorageOverview Compose(bool isDemo, IEnumerable<CharacterDetail> characters, IEnumerable<CharacterOutgoingMail> outgoing,
        IEnumerable<CharacterStorageCapacity> capacities, IEnumerable<ItemInfo> items, StorageCommitments commitments, DateTimeOffset now)
    {
        var catalog = items.ToDictionary(item => item.Observation.ItemId, item => item.Observation);
        var sent = outgoing.ToDictionary(mail => mail.Id);
        var holders = characters.OrderBy(character => character.Name.Value, StringComparer.Ordinal).ThenBy(character => character.Id.Value)
            .Select(character => new StorageHolder(character, ObservedStock.Of(character, now, sent.GetValueOrDefault(character.Id)))).ToArray();
        var capacityByCharacter = capacities.ToDictionary(capacity => capacity.Id);
        var vendorKeep = commitments.ProtectedItems.Concat(AltQuestItemObjective.From(holders.Select(holder => holder.Character), now)
            .Where(row => row.ClaimsStockAt(now)).Select(row => row.Objective.ItemId!.Value)).ToHashSet();
        return new(isDemo, [.. holders.Select(holder => Describe(holder, catalog, vendorKeep,
            capacityByCharacter.GetValueOrDefault(holder.Character.Id), now))], Consolidate(holders, catalog, commitments));
    }

    static StorageCharacter Describe(StorageHolder holder, IReadOnlyDictionary<int, ItemInfoObservation> catalog,
        IReadOnlySet<int> vendorKeep, CharacterStorageCapacity? capacity, DateTimeOffset now)
    {
        var items = holder.Stock.ItemIds.Where(id => !vendorKeep.Contains(id))
            .Select(id => VendorItem(id, holder.Stock.Quantity(id), catalog.GetValueOrDefault(id))).OfType<StorageVendorItem>().ToArray();
        var bags = StorageSpaces.DescribeBags(holder.Stock.Bags.Age, capacity?.Bags, now);
        var bank = StorageSpaces.Describe(holder.Stock.Bank.Age, capacity?.Bank, now);
        return new(holder.Character.Id, holder.Character.Name.Value, bags, bank, VendorTotal(items, bags.Age, bank.Age), items);
    }

    static StorageVendorItem? VendorItem(int itemId, long quantity, ItemInfoObservation? item)
    {
        if (item is { Quality: PoorQuality, VendorSellCopper: long price } && price > 0)
        {
            long? value = quantity <= MaxSafeCopper / price ? quantity * price : null;
            return new(itemId, item.Name, quantity, true, item.Quality, price, value, item.ObservedAt);
        }

        return item is { Quality: not null, VendorSellCopper: not null }
            ? null
            : new(itemId, item?.Name, quantity, false, item?.Quality, item?.VendorSellCopper, null, item?.ObservedAt);
    }

    static long? VendorTotal(StorageVendorItem[] items, ObservedSectionAge bags, ObservedSectionAge bank)
    {
        var candidates = items.Where(item => item.IsCandidate).ToArray();
        var stockComplete = bags.Completeness == SectionCompleteness.Complete && bank.Completeness == SectionCompleteness.Complete;
        var confirmedEmpty = items.Length == 0 && stockComplete;
        if (candidates.Length == 0 && !confirmedEmpty) return null;
        var total = 0L;
        foreach (var candidate in candidates)
        {
            if (candidate.ValueCopper is not { } value || value > MaxSafeCopper - total) return null;
            total += value;
        }

        return total;
    }

    static StorageConsolidation[] Consolidate(StorageHolder[] holders, IReadOnlyDictionary<int, ItemInfoObservation> catalog, StorageCommitments commitments)
    {
        var counts = holders.SelectMany(holder => holder.Stock.ItemIds.Select(id => (Id: id, Quantity: holder.Stock.Quantity(id))))
            .GroupBy(item => item.Id).ToDictionary(item => item.Key, item => item.Sum(row => row.Quantity));
        var partial = holders.SelectMany(holder => StorageStacks.Partials(holder, catalog)).ToLookup(stack => stack.ItemId);
        return [.. counts.OrderBy(item => item.Key).Select(item => Consolidation(item.Key, item.Value, catalog.GetValueOrDefault(item.Key), commitments, partial[item.Key]))
            .Where(item => item.Surplus > 0 || item.PartialStacks.Length > 0)];
    }

    static StorageConsolidation Consolidation(int id, long held, ItemInfoObservation? item, StorageCommitments commitments, IEnumerable<PartialStorageStack> partial)
    {
        var plan = commitments.PlanNeedsByItem.GetValueOrDefault(id);
        var restock = commitments.RestockNeedsByItem.GetValueOrDefault(id);
        var stacks = partial.ToArray();
        StoragePartialStacks[] hints = stacks.Select(stack => (stack.Character.Id, stack.Location, stack.Container)).Distinct().Skip(1).Any()
            ? [.. stacks.GroupBy(stack => (stack.Character.Id, stack.Character.Name.Value, stack.Location))
                .Select(group => new StoragePartialStacks(group.Key.Id, group.Key.Value, group.Key.Location, group.Count()))]
            : [];
        return new(id, item?.Name, held, plan, restock, Math.Max(0L, held - plan - restock), item?.StackSize, hints);
    }
}

sealed record StorageHolder(CharacterDetail Character, ObservedStock Stock);
