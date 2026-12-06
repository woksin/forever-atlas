using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Inventory.Storage.Advising;

namespace ForeverAtlas.Inventory.Storage.Planning;

sealed record SpaceStack(int Number, ObservedItem Item, int Bag, int Slot);

static class SpaceStacks
{
    internal static SpaceStack[] InBags(InventorySection bags, CharacterOutgoingMail? outgoing, DateTimeOffset now)
    {
        var since = outgoing?.RetainedAt(now).Where(mail => mail.SentAt > bags.ObservedAt)
            .SelectMany(mail => mail.Items).Select(item => item.ItemId).ToHashSet() ?? [];
        return [.. (bags.Items ?? []).Select(Identify).OfType<SpaceStack>()
            .GroupBy(stack => (stack.Bag, stack.Slot)).Where(slot => slot.Count() == 1).Select(slot => slot.First())
            .Where(stack => !since.Contains(stack.Item.ItemId))];
    }

    static SpaceStack? Identify(ObservedItem item, int index) =>
        item.Quantity > 0 && StorageStacks.SlotOf(item.Location) is { } slot &&
        int.TryParse(slot.Container, NumberStyles.None, CultureInfo.InvariantCulture, out var bag) && bag is >= 0 and <= 4
            ? new(index + 1, item, bag, slot.Slot) : null;

    internal static (long Quantity, int Freed) Consolidate(SpaceStack[] stacks, int? maxStackSize)
    {
        if (maxStackSize is not > 1) return default;
        var size = maxStackSize.Value;
        return stacks.Where(stack => stack.Item.Quantity < size && stack.Item.Bound.HasValue && stack.Item.SuffixFree == true)
            .GroupBy(stack => stack.Item.Bound).Aggregate((Quantity: 0L, Freed: 0), (total, group) =>
            {
                var units = group.Sum(stack => (long)stack.Item.Quantity);
                var freed = group.Count() - (int)(1 + (units - 1) / size);
                return freed > 0 ? (total.Quantity + units, total.Freed + freed) : total;
            });
    }
}
