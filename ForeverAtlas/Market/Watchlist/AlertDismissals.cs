using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Watchlist;

/// <summary>
/// The dismissal watermark for a watched item. It survives edits to the threshold and removal from the watchlist.
/// </summary>
[ReadModel]
public record AlertDismissals(
    WatchlistEntryId Id,
    WorkspaceId WorkspaceId,
    MarketKey MarketKey,
    AlertDismissal? Real,
    AlertDismissal? Fixture)
{
    public static AlertDismissals? Reduce(WorkspaceItemRemoved removed, AlertDismissals? current) => null;
    public static AlertDismissals? Reduce(WatchlistEntryRemovedWithWorkspace removed, AlertDismissals? current) => null;

    internal AlertDismissal? For(bool isFixture) => isFixture ? Fixture : Real;

    public static AlertDismissals Reduce(WatchlistAlertDismissed dismissed, AlertDismissals? current, EventContext context)
    {
        current ??= new(new(Guid.Parse(context.EventSourceId.Value)), dismissed.WorkspaceId, dismissed.MarketKey, null, null);
        if (current.For(dismissed.IsFixture)?.Covers(dismissed.ObservedAt) == true)
        {
            return current;
        }

        var dismissal = new AlertDismissal(dismissed.ObservedAt, dismissed.SnoozedUntil);
        return dismissed.IsFixture ? current with { Fixture = dismissal } : current with { Real = dismissal };
    }
}

public record AlertDismissal(DateTimeOffset ObservedAt, DateTimeOffset? SnoozedUntil)
{
    internal bool Covers(DateTimeOffset observedAt) => observedAt <= ObservedAt || observedAt < SnoozedUntil;
}
