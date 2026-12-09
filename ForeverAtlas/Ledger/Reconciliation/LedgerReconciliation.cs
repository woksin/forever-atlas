using ForeverAtlas.Ledger.Reconciliation.Dismissing;
using ForeverAtlas.Ledger.Reconciliation.Linking;
using ForeverAtlas.Ledger.Reconciliation.Transfers;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Ledger.Reconciliation;

/// <summary>
/// One cash movement the user declared to be the same as another: the secondary line is a second record of the primary line
/// and leaves the totals.
/// </summary>
public record CashFlowLink(string PrimaryKey, string SecondaryKey, DateTimeOffset LinkedAt);

/// <summary>
/// What the user decided about the cash flows of a workspace: links, dismissed candidate pairs and internal transfers.
/// Nothing here is inferred; every entry came from an explicit command.
/// </summary>
[ReadModel]
public record LedgerReconciliation(
    ReconciliationId Id,
    WorkspaceId WorkspaceId,
    IEnumerable<CashFlowLink> Links,
    IEnumerable<string> DismissedPairs,
    IEnumerable<string> InternalTransfers)
{
    public static LedgerReconciliation? Reduce(WorkspaceItemRemoved removed, LedgerReconciliation? current) => null;
    public static LedgerReconciliation? Reduce(ReconciliationRemovedWithWorkspace removed, LedgerReconciliation? current) => null;

    static LedgerReconciliation Start(WorkspaceId workspaceId, EventContext context) =>
        new(new ReconciliationId(Guid.Parse(context.EventSourceId.Value)), workspaceId, [], [], []);

    public static LedgerReconciliation Reduce(CashFlowsLinked linked, LedgerReconciliation? current, EventContext context)
    {
        current ??= Start(linked.WorkspaceId, context);
        return current with { Links = [.. current.Links, new CashFlowLink(linked.PrimaryKey, linked.SecondaryKey, context.Occurred)] };
    }

    public static LedgerReconciliation Reduce(CashFlowsUnlinked unlinked, LedgerReconciliation? current, EventContext context)
    {
        current ??= Start(unlinked.WorkspaceId, context);
        return current with { Links = [.. current.Links.Where(link => link.SecondaryKey != unlinked.SecondaryKey)] };
    }

    public static LedgerReconciliation Reduce(DuplicateCandidateDismissed dismissed, LedgerReconciliation? current, EventContext context)
    {
        current ??= Start(dismissed.WorkspaceId, context);
        return current with { DismissedPairs = [.. current.DismissedPairs.Where(pair => pair != dismissed.PairKey), dismissed.PairKey] };
    }

    public static LedgerReconciliation Reduce(InternalTransferMarked marked, LedgerReconciliation? current, EventContext context)
    {
        current ??= Start(marked.WorkspaceId, context);
        return current with { InternalTransfers = [.. current.InternalTransfers.Where(key => key != marked.LineKey), marked.LineKey] };
    }

    public static LedgerReconciliation Reduce(InternalTransferUnmarked unmarked, LedgerReconciliation? current, EventContext context)
    {
        current ??= Start(unmarked.WorkspaceId, context);
        return current with { InternalTransfers = [.. current.InternalTransfers.Where(key => key != unmarked.LineKey)] };
    }

    public bool IsLinked(string key) => Links.Any(link => link.PrimaryKey == key || link.SecondaryKey == key);
}
