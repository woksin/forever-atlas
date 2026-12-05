using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_restoring_own_mail_transfers : given.an_exported_workspace
{
    static readonly Guid _oldFarmer = new("0b0b0b0b-0000-4000-8000-000000000003");
    static readonly OwnMailReceipt _receipt = new("fa-sent-1234abcd", ObservedAt.AddDays(-1), ObservedAt, 2500, [new(2780, 2)]);

    void Because()
    {
        _export = _export with
        {
            CharacterIdentities = [.. _export.CharacterIdentities!, new(_oldFarmer, Alias, "farmer-key")],
            OwnMailTransfers = [OwnMailTransferExport.From(new OwnMailTransfer(
                new(Guid.NewGuid()), Guid.NewGuid(), _oldFarmer, OldBankerId, _receipt))]
        };
        Plan(Serialized());
    }

    [Fact]
    public void should_restore_both_sides_using_the_new_character_identities()
    {
        var restored = Recorded<OwnMailTransferCompleted>().Single();
        restored.WorkspaceId.ShouldEqual(_plan!.WorkspaceId);
        restored.Sender.ShouldEqual(CharacterId.For(_plan!.WorkspaceId, Alias, "farmer-key"));
        restored.Recipient.ShouldEqual(NewBankerId);
    }

    [Fact]
    public void should_keep_the_contents_and_pickup_evidence()
    {
        var evidence = Recorded<OwnMailTransferCompleted>().Single().Receipt;
        evidence.Copper.ShouldEqual(_receipt.Copper);
        evidence.Items.ShouldContainOnly(_receipt.Items.Single());
        evidence.SentAt.ShouldEqual(_receipt.SentAt);
        evidence.CompletedAt.ShouldEqual(_receipt.CompletedAt);
    }
}
