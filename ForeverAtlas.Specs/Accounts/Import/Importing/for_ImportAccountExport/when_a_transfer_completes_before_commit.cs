using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Testing.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Specs.Accounts.Import.Importing.for_ImportAccountExport;

public class when_a_transfer_completes_before_commit : Specification
{
    readonly CommandScenario<ImportAccountExport> _scenario = new();
    readonly WorkspaceId _workspace = WorkspaceId.New();
    AccountExport _export = null!;
    CommandResult _result = null!;

    void Establish()
    {
        var at = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        AccountAlias account = "fixture-account";
        var receipt = new OwnMailReceipt("fa-sent-1234abcd", at.AddDays(-1), at, 100, []);
        _scenario.Given.ForEventSource(_workspace).Events(new WorkspaceCreated(new("Personal"), false));
        _scenario.AppendConcurrently(ObservationIdentifier.For("own-mail-transfer", _workspace, receipt.RecordId),
            new OwnMailTransferCompleted(_workspace, CharacterId.For(_workspace, account, "sender"),
                CharacterId.For(_workspace, account, "recipient"), receipt));
        _export = new AccountExport(1, "export:later", "fixture-device", account, new("forever-atlas-addon", "1", 1),
            new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), at,
            [new("sender", "Fixture Sender", null, null, null, null, at, new()),
             new("recipient", "Fixture Recipient", null, null, null, null, at,
                 new() { OwnMailTransfers = [new("sender", receipt)] })]);
    }

    async Task Because() => _result = await _scenario.Execute(new(_workspace, _export));

    [Fact]
    public void should_refuse_the_stale_import() => _result.ValidationResults.ShouldContain(rule =>
        rule.Reason == ValidationResultReason.ConcurrencyViolation && rule.ReasonDetail == "ReadChanged");

    [Fact]
    public Task should_not_append_the_import_batch_or_its_observations() => _scenario.ShouldNotHaveAppendedEvents();

    async Task Destroy() => await _scenario.DisposeAsync();
}
