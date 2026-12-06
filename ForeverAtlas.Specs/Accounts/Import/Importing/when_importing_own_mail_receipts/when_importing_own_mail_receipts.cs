using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Accounts.Import.Importing.when_importing_own_mail_receipts;

public class when_importing_own_mail_receipts
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_append_only_if_not_already_completed_in_this_workspace(bool completedInThisWorkspace)
    {
        using var scenario = new CommandScenario<ImportAccountExport>();
        var workspace = WorkspaceId.New();
        var previousWorkspace = completedInThisWorkspace ? workspace : WorkspaceId.New();
        var at = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        AccountAlias account = "fixture-account";
        var receipt = new OwnMailReceipt("fa-sent-1234abcd", at.AddDays(-1), at, 100, []);
        var previousId = ObservationIdentifier.For("own-mail-transfer", previousWorkspace, receipt.RecordId);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        scenario.Given.ForEventSource(previousId).Events(new OwnMailTransferCompleted(previousWorkspace,
            CharacterId.For(previousWorkspace, account, "sender"), CharacterId.For(previousWorkspace, account, "recipient"), receipt));
        var export = new AccountExport(1, "export:later", "fixture-device", account, new("forever-atlas-addon", "1", 1),
            new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), at,
            [new("sender", "Fixture Sender", null, null, null, null, at, new()),
             new("recipient", "Fixture Recipient", null, null, null, null, at,
                 new() { OwnMailTransfers = [new("sender", receipt)] })]);

        var result = await scenario.Execute(new(workspace, export));

        result.ShouldBeSuccessful();
        if (completedInThisWorkspace)
            scenario.AppendedEvents.Any(entry => entry.Event.Content is OwnMailTransferCompleted).ShouldBeFalse();
        else
            await scenario.ShouldHaveAppendedEvent<ImportAccountExport, OwnMailTransferCompleted>(
                ObservationIdentifier.For("own-mail-transfer", workspace, receipt.RecordId),
                fact => fact.WorkspaceId == workspace && fact.Receipt.RecordId == receipt.RecordId);
    }
}
