using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Accounts.Import.for_ImportTranslation;

public class when_importing_own_mail : Specification
{
    static readonly WorkspaceId _workspace = Guid.NewGuid();
    static readonly AccountAlias _account = new("fixture-account");
    static readonly DateTimeOffset _at = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    static readonly OwnMailReceipt _receipt = new("fa-sent-1234abcd", _at.AddDays(-1), _at, 100, [new(2780, 2)]);

    [Fact]
    public void should_keep_the_same_completed_transfer_identity_in_a_later_snapshot()
    {
        var export = Snapshot("forever-atlas-addon", new("sender", _receipt));
        var first = ImportTranslation.Translate(_workspace, export, false).Single(entry => entry.Event is OwnMailTransferCompleted);
        var again = ImportTranslation.Translate(_workspace, export with { BatchId = "export:later" }, false)
            .Single(entry => entry.Event is OwnMailTransferCompleted);
        first.Event.ShouldEqual(new OwnMailTransferCompleted(_workspace,
            CharacterId.For(_workspace, _account, "sender"), CharacterId.For(_workspace, _account, "recipient"), _receipt));
        again.EventSourceId.ShouldEqual(first.EventSourceId);
    }

    [Theory]
    [InlineData("sent only")]
    [InlineData("sender not in the account")]
    [InlineData("self mail")]
    [InlineData("expired")]
    [InlineData("another source")]
    public void should_not_record_unverified_mail_as_a_completed_transfer(string scenario)
    {
        var export = scenario switch
        {
            "sent only" => Snapshot("forever-atlas-addon", null),
            "sender not in the account" => Snapshot("forever-atlas-addon", new("unlisted", _receipt)),
            "self mail" => Snapshot("forever-atlas-addon", new("recipient", _receipt)),
            "expired" => Snapshot("forever-atlas-addon", new("sender", _receipt with { SentAt = _at.AddDays(-31) })),
            _ => Snapshot("other-source", new("sender", _receipt))
        };
        ImportTranslation.Translate(_workspace, export, false).Any(entry => entry.Event is OwnMailTransferCompleted).ShouldBeFalse();
    }

    static AccountExport Snapshot(string source, ExportedOwnMailTransfer? receipt) => new(
        1, "export:one", "fixture-device", _account, new(source, "1", 1),
        new("Forever", GameRegion.Unknown, GameRuleset.Unknown, GameBuild.Unknown), _at,
        [new("sender", "Fixture Sender", null, null, null, null, _at, new(OutgoingMail: new(1, SectionCompleteness.Partial, _at,
            [new() { RecordId = _receipt.RecordId, RecipientName = "Fixture Recipient", SentAt = _receipt.SentAt, MoneyCopper = 100, CodCopper = 0, Items = [] }]))),
         new("recipient", "Fixture Recipient", null, null, null, null, _at, new() { OwnMailTransfers = receipt is null ? null : [receipt] })]);
}
