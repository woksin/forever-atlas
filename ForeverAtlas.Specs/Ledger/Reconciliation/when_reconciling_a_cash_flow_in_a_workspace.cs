using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Reconciliation.Dismissing;
using ForeverAtlas.Ledger.Reconciliation.Linking;
using ForeverAtlas.Ledger.Reconciliation.Transfers;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Ledger.Reconciliation;

public class when_reconciling_a_cash_flow_in_a_workspace : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_link_only_cash_flows_from_the_selected_workspace(bool ownsEntry)
    {
        var (workspace, reads, owned, selected) = Scenario(ownsEntry);
        var result = await new LinkCashFlows(workspace, owned, selected).Handle(null, reads);

        result.TryGetResult(out _).ShouldEqual(ownsEntry);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_dismiss_a_pair_only_in_its_workspace(bool ownsEntry)
    {
        var (workspace, reads, owned, selected) = Scenario(ownsEntry);
        var result = await new DismissDuplicateCandidate(workspace, owned, selected).Handle(null, reads);

        result.TryGetResult(out _).ShouldEqual(ownsEntry);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_mark_a_transfer_only_in_its_workspace(bool ownsEntry)
    {
        var (workspace, reads, _, selected) = Scenario(ownsEntry);
        var result = await new MarkInternalTransfer(workspace, selected).Handle(null, reads);

        result.TryGetResult(out _).ShouldEqual(ownsEntry);
    }

    static (WorkspaceId Workspace, IDecisionReads Reads, string Owned, string Selected) Scenario(bool ownsEntry)
    {
        var workspace = WorkspaceId.New();
        var owned = new LedgerEntry(LedgerEntryId.New(), workspace, null, CashDirection.Income, LedgerCategory.Other,
            new Copper(100), DateTimeOffset.UnixEpoch, null);
        var selected = owned with { Id = LedgerEntryId.New(), WorkspaceId = ownsEntry ? workspace : WorkspaceId.New() };
        var reads = Substitute.For<IDecisionReads>();
        reads.Get<LedgerEntry>(owned.Id.Value).Returns(DecisionRead<LedgerEntry>.Unprotected(owned.Id.Value, owned));
        reads.Get<LedgerEntry>(selected.Id.Value).Returns(DecisionRead<LedgerEntry>.Unprotected(selected.Id.Value, selected));
        return (workspace, reads, $"entry:{owned.Id.Value:N}", $"entry:{selected.Id.Value:N}");
    }
}
