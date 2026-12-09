using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.OwnTransfers.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Ledger.OwnTransfers.Backup.for_OwnMailTransfersSection;

public class when_restoring_own_mail_transfers : Specification
{
    static readonly Guid Sender = new("0d0d0d0d-0000-4000-8000-000000000001");
    static readonly Guid Recipient = new("0d0d0d0d-0000-4000-8000-000000000002");
    readonly OwnMailTransfersSection _section = new(null!);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    BackupSectionPlan _merge = null!;
    BackupSectionPlan _empty = null!;
    BackupSectionPlan _unknownSender = null!;
    BackupSectionPlan _sameCharacter = null!;

    JsonElement Rows() => JsonDocument.Parse($$$"""
        [{"sender":"{{{Sender}}}","recipient":"{{{Recipient}}}","receipt":{"recordId":"fa-sent-0a","sentAt":"2024-05-01T10:00:00+00:00","completedAt":"2024-05-01T11:00:00+00:00","copper":1,"items":[]}}]
        """).RootElement;

    static CharacterId? Known(Guid id) => id == Sender || id == Recipient ? new CharacterId(id) : null;

    void Because()
    {
        _merge = _section.Restore(Rows(), new BackupRestoreContext { Workspace = _workspace, IsMerge = true, Character = Known });
        _empty = _section.Restore(JsonDocument.Parse("[]").RootElement, BackupRestoreContext.FromResolver(_workspace, Known));
        _unknownSender = _section.Restore(Rows(), BackupRestoreContext.FromResolver(_workspace, id => id == Recipient ? new CharacterId(id) : null));
        _sameCharacter = _section.Restore(Rows(), BackupRestoreContext.FromResolver(_workspace, _ => new CharacterId(Sender)));
    }

    [Fact]
    public void should_not_take_the_section_in_a_merge() => (_merge.Events.Count, _merge.Summaries!.Count, _merge.Refusal is null).ShouldEqual((0, 0, true));

    [Fact]
    public void should_report_nothing_for_an_empty_array() => (_empty.Events.Count, _empty.Summaries!.Count).ShouldEqual((0, 0));

    [Fact]
    public void should_refuse_a_transfer_of_a_character_the_file_does_not_hold() =>
        _unknownSender.Refusal.ShouldEqual("A completed own mail transfer is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_refuse_a_transfer_to_the_same_character() =>
        _sameCharacter.Refusal.ShouldEqual("A completed own mail transfer is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_not_be_merged() => _section.MergeGroups.Count.ShouldEqual(0);

    [Fact]
    public void should_order_its_caps_after_the_gdkp_cap() => _section.CapRules.Select(rule => rule.Order).ShouldEqualInOrder(1490, 1520);
}
