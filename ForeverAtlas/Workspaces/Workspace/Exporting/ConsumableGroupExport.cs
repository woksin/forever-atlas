using ForeverAtlas.Inventory.Restock.Substitutions;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

public record ConsumableGroupExport(Guid Id, string Name, int[] ItemIds)
{
    internal static ConsumableGroupExport From(ConsumableGroup group) => new(group.Id.Value, group.Name, group.ItemIds);

    internal ConsumableGroup ToGroup() => new ConsumableGroup(new(Id), Name, ItemIds).Canonical();

    internal static bool Valid(ConsumableGroupExport[] entries)
    {
        if (entries.Length > ConsumableGroup.MaximumGroups) return false;
        var ids = new HashSet<Guid>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var members = new HashSet<int>();
        return entries.All(row => row is not null && row.Id != Guid.Empty && ids.Add(row.Id) &&
            ConsumableGroup.ValidName(row.Name) && names.Add(row.Name.Trim()) &&
            ConsumableGroup.ValidMembers(row.ItemIds) && row.ItemIds.All(members.Add));
    }
}
