using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Settings.Accessibility;
using ForeverAtlas.Settings.Accessibility.Preferences;
using ForeverAtlas.Settings.Accessibility.Preferences.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Settings.Accessibility.Preferences.Backup.for_AccessibilityPreferencesSection;

public class when_restoring_a_legacy_export : Specification
{
    readonly WorkspaceId _workspace = WorkspaceId.New();
    AccessibilityPreferencesSection _section = null!;
    BackupSectionPlan _valid = null!;
    BackupSectionPlan _unsupportedScale = null!;

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        var context = BackupRestoreContext.FromResolver(_workspace, _ => null);
        _valid = _section.Restore(Parse("""{"reducedMotion":1,"contrast":1,"textScalePercent":150,"timeFormat":1}"""), context);
        _unsupportedScale = _section.Restore(Parse("""{"reducedMotion":1,"contrast":1,"textScalePercent":133,"timeFormat":1}"""), context);
    }

    [Fact]
    public void should_restore_the_preferences_on_the_workspace_stream() =>
        _valid.Events.Single().EventSourceId.Value.ShouldEqual(_workspace.Value.ToString("D"));

    [Fact]
    public void should_refuse_an_unsupported_text_scale_as_the_legacy_import_did() =>
        _unsupportedScale.Refusal.ShouldEqual("The accessibility preferences section is not something Forever Atlas would have exported, so nothing was imported.");

    static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();
}
