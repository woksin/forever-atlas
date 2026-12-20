using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.Splits.Payouts;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Ledger.GroupSplits;

internal static class GroupSplitCash
{
    internal static EventForEventSourceId[] RecordPayout(GroupSplit split, int seat, long amount, DateTimeOffset sentAt)
    {
        var id = ForSeat(split.Id, seat);
        return [new(split.Id, new GroupSplitPayoutMarkedSent(seat, sentAt)),
            new(id, new GroupSplitPayoutRecordedInLedger(split.WorkspaceId, split.CharacterId, new(amount), sentAt)),
            new(split.WorkspaceId, new WorkspaceGroupSplitPayoutIndexed(id.Value))];
    }

    internal static LedgerEntryId ForSeat(GroupSplitId split, int seat) =>
        new(ObservationIdentifier.For("group-split-payout", new WorkspaceId(split.Value), seat.ToString(CultureInfo.InvariantCulture)));
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("group-split-payout-recorded-in-ledger")]
public record GroupSplitPayoutRecordedInLedger(WorkspaceId WorkspaceId, CharacterId CharacterId, Copper Amount, DateTimeOffset SentAt);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-payout-voided-in-ledger")]
public record GroupSplitPayoutVoidedInLedger;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-group-split-payout-indexed")]
public record WorkspaceGroupSplitPayoutIndexed(Guid EntryId);
