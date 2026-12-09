using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries.Recording;
using ForeverAtlas.Ledger.Reconciliation;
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
        await using var scenario = new CommandScenario<LinkCashFlows>();
        var (workspace, owned, selected) = SeedEntries(scenario, ownsEntry);
        var result = await scenario.Execute(new(workspace, owned, selected));

        await ShouldRespectOwnership(scenario, result, ownsEntry);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_dismiss_a_pair_only_in_its_workspace(bool ownsEntry)
    {
        await using var scenario = new CommandScenario<DismissDuplicateCandidate>();
        var (workspace, owned, selected) = SeedEntries(scenario, ownsEntry);
        var result = await scenario.Execute(new(workspace, owned, selected));

        await ShouldRespectOwnership(scenario, result, ownsEntry);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_mark_a_transfer_only_in_its_workspace(bool ownsEntry)
    {
        await using var scenario = new CommandScenario<MarkInternalTransfer>();
        var (workspace, _, selected) = SeedEntries(scenario, ownsEntry);
        var result = await scenario.Execute(new(workspace, selected));

        await ShouldRespectOwnership(scenario, result, ownsEntry);
    }

    static (WorkspaceId Workspace, CashFlowKey Owned, CashFlowKey Selected) SeedEntries<TCommand>(CommandScenario<TCommand> scenario, bool ownsEntry)
        where TCommand : class
    {
        var workspace = WorkspaceId.New();
        var owned = LedgerEntryId.New();
        var selected = LedgerEntryId.New();
        var recorded = new LedgerEntryRecorded(workspace, null, CashDirection.Income, LedgerCategory.Other,
            new Copper(100), DateTimeOffset.UnixEpoch, null);
        scenario.Given.ForEventSource(owned).Events(recorded);
        scenario.Given.ForEventSource(selected).Events(recorded with { WorkspaceId = ownsEntry ? workspace : WorkspaceId.New() });
        return (workspace, new($"entry:{owned.Value:N}"), new($"entry:{selected.Value:N}"));
    }

    static async Task ShouldRespectOwnership<TCommand>(CommandScenario<TCommand> scenario, CommandResult result, bool ownsEntry)
        where TCommand : class
    {
        if (ownsEntry)
        {
            result.ShouldBeSuccessful();
        }
        else
        {
            result.ShouldHaveValidationErrorBecauseOf(ValidationResultReason.Rule);
            await scenario.ShouldNotHaveAppendedEvents();
        }
    }
}
