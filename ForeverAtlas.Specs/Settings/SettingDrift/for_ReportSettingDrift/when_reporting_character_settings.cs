using ForeverAtlas.Settings.SettingDrift;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Drift = ForeverAtlas.Settings.SettingDrift.SettingDrift;

namespace ForeverAtlas.Specs.Settings.SettingDrift.for_ReportSettingDrift;

public class when_reporting_character_settings : Specification
{
    [Theory]
    [InlineData("portal", "1")]
    [InlineData("accountName", "1")]
    [InlineData("password", "1")]
    [InlineData("token", "1")]
    [InlineData("uiScale", "Canary")]
    [InlineData("showTimestamps", "%H:%M Canary")]
    public void should_reject_unapproved_settings_even_if_sent_directly(string name, string value)
    {
        var report = new SettingDriftReport([new(Guid.NewGuid(), null, new(DateTimeOffset.UnixEpoch, 0, [new(name, value)]))]);

        new ReportSettingDriftValidator().Validate(new ReportSettingDrift(WorkspaceId.New(), report)).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void should_reject_a_character_outside_the_workspace()
    {
        var owner = WorkspaceId.New();
        var report = new SettingDriftReport([new(Guid.NewGuid(), null, null)]);

        var result = new ReportSettingDrift(owner, report).Handle(new WorkspaceContents(owner, false, [], []), null);

        (result.TryGetError(out var refusal) && refusal.Members.Contains(nameof(ReportSettingDrift.Report), StringComparer.OrdinalIgnoreCase)).ShouldBeTrue();
    }

    [Fact]
    public void should_replace_previous_readings_and_clear_them_on_workspace_deletion()
    {
        var workspace = WorkspaceId.New();
        var context = EventContext.EmptyWithEventSourceId(workspace);
        var main = Guid.NewGuid();
        var alt = Guid.NewGuid();
        var first = new SettingDriftReport([new(main, null, new(DateTimeOffset.UnixEpoch, 0, [new("uiScale", "1")])), new(alt, null, null)]);
        var second = new SettingDriftReport([new(main, null, null)]);
        var original = Drift.Reduce(new SettingDriftReported(first), null, context);

        var replaced = Drift.Reduce(new SettingDriftReported(second), original, context);

        replaced.Id.ShouldEqual(workspace);
        replaced.Report.ShouldEqual(second);
        Drift.Reduce(new WorkspaceDeleted(), replaced).ShouldBeNull();
    }
}
