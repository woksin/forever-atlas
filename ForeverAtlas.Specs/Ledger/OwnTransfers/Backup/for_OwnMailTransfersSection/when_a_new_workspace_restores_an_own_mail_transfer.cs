using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Ledger.OwnTransfers.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Ledger.OwnTransfers.Backup.for_OwnMailTransfersSection;

// Migrated from the central import plan spec when_restoring_own_mail_transfers.
public class when_a_new_workspace_restores_an_own_mail_transfer : Specification
{
    static readonly Guid OldSender = new("0d0d0d0d-0000-4000-8000-000000000011");
    static readonly Guid OldRecipient = new("0d0d0d0d-0000-4000-8000-000000000012");
    static readonly CharacterId NewSender = new(Guid.Parse("0d0d0d0d-0000-4000-8000-000000000021"));
    static readonly CharacterId NewRecipient = new(Guid.Parse("0d0d0d0d-0000-4000-8000-000000000022"));
    readonly WorkspaceId _workspace = WorkspaceId.New();
    OwnMailTransferCompleted _restored = null!;

    void Because() => _restored = (OwnMailTransferCompleted)new OwnMailTransfersSection(null!).Restore(JsonDocument.Parse($$$"""
        [{"sender":"{{{OldSender}}}","recipient":"{{{OldRecipient}}}","receipt":{"recordId":"fa-sent-1234abcd","sentAt":"2024-05-01T10:00:00+00:00","completedAt":"2024-05-01T11:00:00+00:00","copper":2500,"items":[{"itemId":2780,"quantity":2}]}}]
        """).RootElement, BackupRestoreContext.FromResolver(_workspace, id => id == OldSender ? NewSender : id == OldRecipient ? NewRecipient : null))
        .Events.Single().Event;

    [Fact]
    public void should_restore_both_sides_using_the_new_character_identities() =>
        (_restored.WorkspaceId, _restored.Sender, _restored.Recipient).ShouldEqual((_workspace, NewSender, NewRecipient));

    [Fact]
    public void should_keep_the_contents_and_pickup_evidence() =>
        (_restored.Receipt.Copper, _restored.Receipt.Items.Single().Quantity, _restored.Receipt.SentAt, _restored.Receipt.CompletedAt)
            .ShouldEqual((2500, 2, new DateTimeOffset(2024, 5, 1, 10, 0, 0, TimeSpan.Zero), new DateTimeOffset(2024, 5, 1, 11, 0, 0, TimeSpan.Zero)));
}
