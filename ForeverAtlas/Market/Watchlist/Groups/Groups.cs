using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Watchlist.Groups;

public record WatchlistGroupsId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static WatchlistGroupsId For(WorkspaceId workspaceId) => new(MarketIdentifier.For("watchlist-groups", workspaceId.Value.ToString("N")));
}

public record WatchlistGroup(Guid Id, string Name)
{
    internal const int MaximumNameLength = 48;
    internal static bool ValidName(string? name, int maxLength) =>
        !string.IsNullOrWhiteSpace(name) && name.Length <= maxLength && !name.Any(char.IsControl);
}

/// <summary>Player-defined group names for this workspace. Membership lives on market-specific watchlist entries.</summary>
[ReadModel]
public record WatchlistGroups(WatchlistGroupsId Id, WorkspaceId WorkspaceId, WatchlistGroup[] Groups)
{
    internal const int MaximumGroups = 32;

    internal static ISubject<IEnumerable<WatchlistGroups>> ObserveInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<WatchlistGroups>(groups => groups.WorkspaceId == workspaceId);

    public static WatchlistGroups Reduce(WatchlistGroupChanged changed, WatchlistGroups? current) =>
        new(WatchlistGroupsId.For(changed.WorkspaceId), changed.WorkspaceId, WithGroup(current?.Groups ?? [], changed.GroupId, changed.Name));

    public static WatchlistGroups? Reduce(WorkspaceItemRemoved removed, WatchlistGroups? current) => null;
    public static WatchlistGroups? Reduce(WatchlistGroupsRemovedWithWorkspace removed, WatchlistGroups? current) => null;

    internal static WatchlistGroup[] WithGroup(WatchlistGroup[] groups, Guid id, string? name)
    {
        var others = groups.Where(group => group.Id != id);
        return name is null ? [.. others] : [.. others, new(id, name)];
    }

    internal static bool CanSet(WatchlistGroup[] groups, Guid id, string name) =>
        (groups.Length < MaximumGroups || groups.Any(group => group.Id == id)) &&
        !groups.Any(group => group.Id != id && StringComparer.OrdinalIgnoreCase.Equals(group.Name, name));
}
