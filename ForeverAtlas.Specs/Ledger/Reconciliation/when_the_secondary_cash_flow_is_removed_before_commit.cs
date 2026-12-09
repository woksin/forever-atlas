using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries.Recording;
using ForeverAtlas.Ledger.Reconciliation.Linking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Ledger.Reconciliation;

public class when_the_secondary_cash_flow_is_removed_before_commit : Specification
{
    readonly CommandScenario<LinkCashFlows> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    readonly LedgerEntryId _primary = LedgerEntryId.New();
    AuctionMailRecordId _secondary = null!;
    CommandResult _result = null!;

    void Establish()
    {
        var character = CharacterId.New();
        AuctionMailRecordKey key = new("observed-invoice");
        _secondary = AuctionMailRecordId.For(_workspace, character, key);
        _scenario.Given.ForEventSource(_primary).Events(new LedgerEntryRecorded(_workspace, character,
            CashDirection.Expense, LedgerCategory.Other, new(100), DateTimeOffset.UnixEpoch, null));
        _scenario.Given.ForEventSource(_secondary).Events(new PersonalAuctionPurchaseObserved(_workspace, ImportBatchId.New(),
            character, key, "Example item", null, 1, new(100), DateTimeOffset.UnixEpoch, null, false));
        _scenario.AppendConcurrently(_secondary, new WorkspaceItemRemoved());
    }

    async Task Because() => _result = await _scenario.Execute(new(
        _workspace, new($"entry:{_primary.Value:N}"), new($"mail:{_secondary.Value:N}")));

    [Fact]
    public void should_refuse_the_stale_link() => _result.ValidationResults.ShouldContain(error =>
        error.Reason == ValidationResultReason.ConcurrencyViolation && error.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_link() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
