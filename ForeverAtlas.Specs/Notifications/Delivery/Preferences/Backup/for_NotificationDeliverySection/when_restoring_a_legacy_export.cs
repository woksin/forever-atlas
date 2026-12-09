using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Notifications.Delivery.Preferences.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Notifications.Delivery.Preferences.Backup.for_NotificationDeliverySection;

public class when_restoring_a_legacy_export : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    NotificationDeliverySection _section = null!;
    BackupSectionPlan _valid = null!;
    BackupSectionPlan _quietWithoutDays = null!;
    BackupEntry[] _preview = [];

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        var context = BackupRestoreContext.FromResolver(_workspace, _ => null);
        _valid = _section.Restore(Parse("""{"quietEnabled":true,"startMinute":1320,"endMinute":420,"daysMask":127,"groupingEnabled":true}"""), context);
        _quietWithoutDays = _section.Restore(Parse("""{"quietEnabled":true,"startMinute":1320,"endMinute":420,"daysMask":0,"groupingEnabled":true}"""), context);
        _preview = _section.Preview(Parse("""{"quietEnabled":true,"startMinute":1320,"endMinute":420,"daysMask":127,"groupingEnabled":true}"""), BackupPreviewSide.Empty);
    }

    [Fact]
    public void should_restore_the_policy_on_the_workspace_stream() =>
        _valid.Events.Single().ShouldEqual(new(_workspace, new NotificationDeliveryPreferencesSet(true, 1320, 420, 127, true)));

    [Fact]
    public void should_refuse_quiet_hours_on_no_day_as_the_legacy_import_did() =>
        _quietWithoutDays.Refusal.ShouldEqual("The notification delivery section is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_compare_the_value_as_one_workspace_wide_row() =>
        (_preview.Single().Character, _preview.Single().Key).ShouldEqual(((Guid?)null, string.Empty));

    static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();
}
