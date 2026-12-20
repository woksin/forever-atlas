using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Ledger.GroupSplits;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Splits.Payouts;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record MarkGroupSplitPayoutSent(WorkspaceId WorkspaceId, GroupSplitId SplitId, int Seat, long ExpectedCopper) : IGroupSplitCommand
{
    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        GroupSplit? split, TimeProvider clock)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId, edit: false) is { } refusal) return refusal;
        if (!WorkspaceContents.OwnsCharacter(workspace, split!.CharacterId)) return SplitChange.Error("The banker character is no longer in this workspace.");
        if (Seat <= 1 || Seat > split.SeatCount) return SplitChange.Error("Choose a payout seat other than the banker.");
        if (split.Sent.Any(sent => sent.Seat == Seat)) return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);
        var amount = SplitMath.Calculate(split).Shares[Seat - 1];
        if (amount <= 0 || amount != ExpectedCopper) return SplitChange.Error("Check the current seat amount before marking it sent.");
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
            GroupSplitCash.RecordPayout(split, Seat, amount, clock.GetUtcNow()));
    }
}

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record UnmarkGroupSplitPayout(WorkspaceId WorkspaceId, GroupSplitId SplitId, int Seat) : IGroupSplitCommand
{
    public Result<IEnumerable<EventForEventSourceId>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId, edit: false) is { } refusal) return refusal;
        if (Seat <= 1 || Seat > split!.SeatCount) return SplitChange.Error("Choose a payout seat other than the banker.");
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(split.Sent.Any(sent => sent.Seat == Seat)
            ? [new(SplitId, new GroupSplitPayoutUnmarked(Seat)), new(GroupSplitCash.ForSeat(SplitId, Seat), new GroupSplitPayoutVoidedInLedger())]
            : []);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-payout-marked-sent")]
public record GroupSplitPayoutMarkedSent(int Seat, DateTimeOffset SentAt);

public record SplitSentPayout(int Seat, DateTimeOffset SentAt);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-payout-unmarked")]
public record GroupSplitPayoutUnmarked(int Seat);
