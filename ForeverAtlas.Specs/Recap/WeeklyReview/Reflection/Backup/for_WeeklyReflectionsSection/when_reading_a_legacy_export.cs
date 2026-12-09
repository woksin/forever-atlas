using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
using ForeverAtlas.Recap.WeeklyReview.Reflection.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Recap.WeeklyReview.Reflection.Backup.for_WeeklyReflectionsSection;

public class when_reading_a_legacy_export : Specification
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    WeeklyReflectionsSection _section = null!;
    BackupEntry[] _preview = [];
    BackupSectionPlan? _restore;
    BackupGuarded? _guarded;
    BackupGuarded? _absent;

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        using var document = JsonDocument.Parse("""[{"weekStart":"2031-06-02","worked":"a","didNotWork":"b","nextFocus":"c"}]""");
        var value = document.RootElement.Clone();
        _section.Bind(value, Json);
        _preview = _section.Preview(value, BackupPreviewSide.Empty);
        _restore = _section.Restore(value, BackupRestoreContext.FromResolver(_workspace, _ => null));
        _guarded = _section.Guarded(new(new Dictionary<Type, object?> { [typeof(WeeklyReflectionBook)] = new WeeklyReflectionBook(_workspace, [new("2031-06-02", "a", "b", "c")]) }), Json);
        _absent = _section.Guarded(BackupGuardedReads.None, Json);
    }

    [Fact] public void should_preview_the_week_keyed_by_its_start() => _preview.Single().Key.ShouldEqual("2031-06-02");

    [Fact] public void should_restore_the_week_as_a_saved_reflection() => ((WeeklyReflectionSaved)_restore!.Events.Single().Event).Reflection.WeekStart.ShouldEqual("2031-06-02");

    [Fact] public void should_report_one_restored_week() => _restore!.Summaries!.Single().Restored.ShouldEqual(1);

    [Fact] public void should_compare_the_protected_book() => _guarded!.Value!.Value.GetArrayLength().ShouldEqual(1);

    [Fact] public void should_treat_an_absent_protected_book_as_no_value() => _absent!.Value.ShouldBeNull();
}
