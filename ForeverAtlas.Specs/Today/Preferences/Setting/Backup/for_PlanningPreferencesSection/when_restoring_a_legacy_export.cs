using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Today.Preferences.Setting;
using ForeverAtlas.Today.Preferences.Setting.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Today.Preferences.Setting.Backup.for_PlanningPreferencesSection;

public class when_restoring_a_legacy_export : Specification
{
    static readonly DateTimeOffset SetAt = new(2031, 6, 1, 8, 0, 0, TimeSpan.Zero);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    PlanningPreferencesSection _section = null!;
    BackupSectionPlan _valid = null!;
    BackupSectionPlan _kindInBothLists = null!;
    BackupSectionPlan _neverSet = null!;
    BackupEntry[] _differingOnlyInSetAt = [];

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        var context = BackupRestoreContext.FromResolver(_workspace, _ => null);
        _valid = _section.Restore(Parse(Planning("[]", "[]", "2031-06-01T08:00:00+00:00")), context);
        _kindInBothLists = _section.Restore(Parse(Planning("[\"farm\"]", "[\"farm\"]", "2031-06-01T08:00:00+00:00")), context);
        _neverSet = _section.Restore(Parse(Planning("[]", "[]", "0001-01-01T00:00:00+00:00")), context);
        _differingOnlyInSetAt =
        [
            .. _section.Preview(Parse(Planning("[]", "[]", "2031-06-01T08:00:00+00:00")), BackupPreviewSide.Empty),
            .. _section.Preview(Parse(Planning("[]", "[]", "2032-01-01T08:00:00+00:00")), BackupPreviewSide.Empty)
        ];
    }

    [Fact]
    public void should_restore_the_preferences_at_the_time_they_were_set() => _valid.Events.Single().Occurred.ShouldEqual(SetAt);

    [Fact]
    public void should_refuse_a_kind_in_both_lists_as_the_legacy_import_did() =>
        _kindInBothLists.Refusal.ShouldEqual("The planning preferences section is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact]
    public void should_refuse_preferences_without_a_set_time() => _neverSet.Refusal.ShouldNotBeNull();

    [Fact]
    public void should_not_compare_the_set_time() => _differingOnlyInSetAt[0].Content.ShouldEqual(_differingOnlyInSetAt[1].Content);

    static string Planning(string avoided, string preferred, string setAt) =>
        $$"""{"objective":"balanced","availableMinutes":60,"reserveCopper":0,"maxRisk":0.5,"avoidedKinds":{{avoided}},"preferredKinds":{{preferred}},"goldWeight":1,"progressWeight":1,"riskWeight":1,"preferenceWeight":1,"demoteContentAffected":false,"setAt":"{{setAt}}"}""";

    static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();
}
