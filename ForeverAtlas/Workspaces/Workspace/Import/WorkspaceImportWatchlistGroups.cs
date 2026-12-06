using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.SettingGroup;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        HashSet<Guid> _watchGroupIds = [];

        string? AddWatchlistGroups()
        {
            var incoming = export.WatchlistGroups ?? [];
            if (incoming.Length > WatchlistGroups.MaximumGroups) return $"The watchlist groups section {Invalid}";
            var id = WatchlistGroupsId.For(workspace);
            var seen = new HashSet<Guid>();
            var groups = (seed?.WatchGroups ?? []).ToDictionary(group => group.Id);
            foreach (var group in incoming)
            {
                if (group is null || group.Id == Guid.Empty || !seen.Add(group.Id) ||
                    !WatchlistGroup.ValidName(group.Name, WatchlistGroup.MaximumNameLength))
                    return $"A watchlist group {Invalid}";
                var name = group.Name.Trim();
                groups[group.Id] = group with { Name = name };
                Events.Add(new(id, new WatchlistGroupChanged(workspace, group.Id, name)));
            }
            if (groups.Count > WatchlistGroups.MaximumGroups || groups.Values.Select(group => group.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase).Count() != groups.Count)
                return $"The watchlist groups section {Invalid} Group names must be unique.";
            _watchGroupIds = [.. groups.Keys];
            if (incoming.Length > 0) Sections.Add(new(WorkspaceImportSections.WatchlistGroups, incoming.Length, 0));
            return null;
        }
    }
}
