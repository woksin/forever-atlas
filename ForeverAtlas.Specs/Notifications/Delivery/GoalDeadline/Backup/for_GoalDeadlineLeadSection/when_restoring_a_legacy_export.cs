using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Notifications.Delivery.GoalDeadline;
using ForeverAtlas.Notifications.Delivery.GoalDeadline.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Notifications.Delivery.GoalDeadline.Backup.for_GoalDeadlineLeadSection;

public class when_restoring_a_legacy_export : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    GoalDeadlineLeadSection _section = null!;
    BackupSectionPlan _valid = null!;
    BackupSectionPlan _tooLong = null!;
    BackupGuarded? _guardedWithoutRead;

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        var context = BackupRestoreContext.FromResolver(_workspace, _ => null);
        _valid = _section.Restore(Parse("""{"leadDays":14}"""), context);
        _tooLong = _section.Restore(Parse("""{"leadDays":366}"""), context);
        _guardedWithoutRead = _section.Guarded(BackupGuardedReads.None, JsonSerializerOptions.Web);
    }

    [Fact]
    public void should_restore_the_lead_on_the_workspace_stream() =>
        _valid.Events.Single().ShouldEqual(new(_workspace, new GoalDeadlineLeadSet(14)));

    [Fact]
    public void should_refuse_a_lead_beyond_a_year_as_the_legacy_import_did() =>
        _tooLong.Refusal.ShouldEqual("The goal deadline lead section is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_remove_the_advisory_snapshot_when_the_protected_read_holds_no_lead() =>
        _guardedWithoutRead!.Value.ShouldBeNull();

    static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();
}
