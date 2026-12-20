using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.Entries.Recording;
using ForeverAtlas.Ledger.Entries.Voiding;
using ForeverAtlas.Ledger.Gdkp.Recording;
using ForeverAtlas.Ledger.Gdkp.Removing;
using ForeverAtlas.Ledger.Gdkp.Revising;
using ForeverAtlas.Ledger.GroupSplits;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Ledger.Entries;

[ReadModel]
public record LedgerEntry(
    LedgerEntryId Id,
    WorkspaceId WorkspaceId,
    CharacterId? CharacterId,
    CashDirection Direction,
    LedgerCategory Category,
    Copper Amount,
    DateTimeOffset HappenedAt,
    string? Description,
    bool IsVoided = false)
{
    public static LedgerEntry? Reduce(WorkspaceItemRemoved removed, LedgerEntry? current) => null;
    public static LedgerEntry? Reduce(LedgerEntryRemovedWithWorkspace removed, LedgerEntry? current) => null;

    public static LedgerEntry Reduce(LedgerEntryRecorded recorded, LedgerEntry? current, EventContext context) =>
        current ?? new(
            new LedgerEntryId(Guid.Parse(context.EventSourceId.Value)),
            recorded.WorkspaceId,
            recorded.CharacterId,
            recorded.Direction,
            recorded.Category,
            recorded.Amount,
            recorded.HappenedAt,
            recorded.Description);

    public static LedgerEntry Reduce(GdkpCashRecorded recorded, LedgerEntry? current, EventContext context) =>
        current ?? new(new LedgerEntryId(Guid.Parse(context.EventSourceId.Value)), recorded.WorkspaceId, recorded.CharacterId,
            recorded.Direction, LedgerCategory.Gdkp, recorded.Amount, recorded.RaidDate.ToLedgerDate(), recorded.Raid.Value);

    public static LedgerEntry Reduce(GroupSplitPayoutRecordedInLedger recorded, LedgerEntry? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), recorded.WorkspaceId, recorded.CharacterId, CashDirection.Expense,
            LedgerCategory.GroupSplitPayout, recorded.Amount, recorded.SentAt, null);

    public static LedgerEntry? Reduce(GroupSplitPayoutVoidedInLedger voided, LedgerEntry? current) =>
        current is { Category: LedgerCategory.GroupSplitPayout } ? current with { IsVoided = true } : current;

    public static LedgerEntry? Reduce(GdkpCashRevised revised, LedgerEntry? current) =>
        current is { Category: LedgerCategory.Gdkp, IsVoided: false } ? revised.ApplyTo(current) : current;

    public static LedgerEntry? Reduce(LedgerEntryVoided voided, LedgerEntry? current) =>
        current is null ? null : current with { IsVoided = true };

    public static LedgerEntry? Reduce(GdkpCashUnvoided unvoided, LedgerEntry? current) =>
        current is { Category: LedgerCategory.Gdkp, IsVoided: true } ? current with { IsVoided = false } : current;
}
