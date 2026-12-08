using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries.Recording;
using ForeverAtlas.Ledger.Reconciliation.Linking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Ledger.Reconciliation.Linking.for_LinkCashFlows;

public class when_linking_with_read_protection_capped : Specification
{
    [Theory]
    [InlineData("Off")]
    [InlineData("Measure")]
    public async Task should_refuse_to_link_owned_cash_flows_without_enforced_protection(string maximumMode)
    {
        await using var scenario = new CommandScenario<LinkCashFlows>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        var workspace = WorkspaceId.New();
        var character = CharacterId.New();
        var primary = LedgerEntryId.New();
        AuctionMailRecordKey key = new("observed-invoice");
        var secondary = AuctionMailRecordId.For(workspace, character, key);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        scenario.Given.ForEventSource(primary).Events(new LedgerEntryRecorded(workspace, character,
            CashDirection.Expense, LedgerCategory.Other, new(100), DateTimeOffset.UnixEpoch, null));
        scenario.Given.ForEventSource(secondary).Events(new PersonalAuctionPurchaseObserved(workspace, ImportBatchId.New(),
            character, key, "Example item", null, 1, new(100), DateTimeOffset.UnixEpoch, null, false));

        var result = await scenario.Execute(new(workspace, new($"entry:{primary.Value:N}"), new($"mail:{secondary.Value:N}")),
            TestContext.Current.CancellationToken);

        result.ExceptionMessages.ShouldContain(new ProtectedDecisionReadRequiresProtectedCommand().Message);
        result.IsRetryable.ShouldBeFalse();
        await scenario.ShouldNotHaveAppendedEvents();
    }
}
