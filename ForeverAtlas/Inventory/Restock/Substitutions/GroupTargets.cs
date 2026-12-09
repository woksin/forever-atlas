namespace ForeverAtlas.Inventory.Restock.Substitutions;

internal sealed class GroupTargets(IEnumerable<ConsumableGroup> groups)
{
    readonly Dictionary<int, ConsumableGroup> _byItem = groups.SelectMany(group => group.ItemIds.Select(item => (item, group)))
        .ToDictionary(row => row.item, row => row.group);

    internal bool Includes(int itemId) => _byItem.ContainsKey(itemId);

    internal IEnumerable<IGrouping<ConsumableGroup, T>> Grouped<T>(IEnumerable<T> targets, Func<T, int> itemId) =>
        targets.Where(target => Includes(itemId(target))).GroupBy(target => _byItem[itemId(target)]);
}
