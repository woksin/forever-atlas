using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ForeverAtlas.Specs.Accounts.Import.Importing.for_ImportAccountExport;

public class when_importing_own_mail_with_a_read_protection_ceiling : Specification
{
    public enum ImportCase
    {
        CompletedTransfer,
        SenderOutsideExport,
        DuplicateBatch
    }

    [Theory]
    [InlineData("Off", ImportCase.CompletedTransfer)]
    [InlineData("Measure", ImportCase.CompletedTransfer)]
    [InlineData("On", ImportCase.CompletedTransfer)]
    [InlineData("Off", ImportCase.SenderOutsideExport)]
    [InlineData("Off", ImportCase.DuplicateBatch)]
    public async Task should_require_protection_only_for_translated_transfers_in_a_new_batch(string maximumMode, ImportCase importCase)
    {
        await using var scenario = new CommandScenario<ImportAccountExport>();
        scenario.Services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["ReadProtection:MaximumMode"] = maximumMode }).Build());
        var workspace = WorkspaceId.New();
        var at = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        AccountAlias account = "fixture-account";
        BatchKey batch = "export:one";
        var batchId = ImportBatchId.For(workspace, batch);
        var receipt = new OwnMailReceipt("fa-sent-1234abcd", at.AddDays(-1), at, 100, []);
        var transferSource = ObservationIdentifier.For("own-mail-transfer", workspace, receipt.RecordId);
        var sender = new ExportedCharacter("sender", "Fixture Sender", null, null, null, null, at, new());
        var recipient = new ExportedCharacter("recipient", "Fixture Recipient", null, null, null, null, at,
            new() { OwnMailTransfers = [new("sender", receipt)] });
        var export = new AccountExport(1, batch.Value, "fixture-device", account, new("forever-atlas-addon", "1", 1),
            new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), at,
            importCase == ImportCase.SenderOutsideExport ? [recipient] : [sender, recipient]);
        scenario.Given.ForEventSource(workspace).Events(new WorkspaceCreated(new("Personal"), false));
        if (importCase == ImportCase.CompletedTransfer)
        {
            scenario.Given.ForEventSource(transferSource).Events(new OwnMailTransferCompleted(workspace,
                CharacterId.For(workspace, account, "sender"), CharacterId.For(workspace, account, "recipient"), receipt));
        }
        if (importCase == ImportCase.DuplicateBatch)
        {
            scenario.Given.ForEventSource(batchId).Events(new AccountExportImported(workspace, batch, account,
                export.Source.Id, export.Source.Version, export.Source.ExportGeneration, export.Game.Build, at, 2, false));
        }

        var result = await scenario.Execute(new(workspace, export), TestContext.Current.CancellationToken);

        if (importCase == ImportCase.CompletedTransfer && maximumMode != "On")
        {
            result.ShouldBeAuthorized();
            result.ShouldBeValid();
            result.ShouldHaveExceptions();
            result.IsMissingHandler.ShouldBeFalse();
            result.IsRetryable.ShouldBeFalse();
            await scenario.ShouldNotHaveAppendedEvents();
            return;
        }

        result.ShouldBeSuccessful();
        if (importCase == ImportCase.DuplicateBatch)
        {
            await scenario.ShouldNotHaveAppendedEvents();
            return;
        }
        await scenario.ShouldHaveAppendedEvent<ImportAccountExport, AccountExportImported>(batchId);
        await scenario.ShouldNotHaveAppendedEvents(transferSource);
    }
}
