using System.Text.Json;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
using ForeverAtlas.Recap.WeeklyReview.Reflection.Backup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Recap.WeeklyReview.Reflection.Backup.for_WeeklyReflectionsSection;

public class when_restoring_weeks : Specification
{
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    readonly WorkspaceId _workspace = WorkspaceId.New();
    WeeklyReflectionsSection _section = null!;
    BackupSectionPlan _newImport = null!;
    BackupSectionPlan _merge = null!;
    BackupSectionPlan _invalid = null!;
    BackupSectionPlan _tooMany = null!;

    void Establish() => _section = new(Substitute.For<IReadModels>());

    void Because()
    {
        var two = Parse("""[{"weekStart":"2031-06-02","worked":"a","didNotWork":"b","nextFocus":"c"},{"weekStart":"2031-06-09","worked":"d","didNotWork":"","nextFocus":""}]""");
        _newImport = _section.Restore(two, BackupRestoreContext.FromResolver(_workspace, _ => null));

        var selected = _section.Merge([new BackupEntry(null, "2031-06-09", "", two.EnumerateArray().Last())]);
        _merge = _section.Restore(selected, new BackupRestoreContext { Workspace = _workspace, Character = _ => null, IsMerge = true, Json = Json });

        _invalid = _section.Restore(Parse("""[{"weekStart":"2031-06-03","worked":"a","didNotWork":"","nextFocus":""}]"""), BackupRestoreContext.FromResolver(_workspace, _ => null));

        var mondays = Enumerable.Range(0, WeeklyReflectionBook.MaximumWeeks).Select(week => new DateOnly(2031, 6, 2).AddDays(week * 7)).ToArray();
        var live = JsonSerializer.SerializeToElement(mondays.Select(day => new { weekStart = day.ToString("yyyy-MM-dd") }), Json);
        _tooMany = _section.Restore(Parse("""[{"weekStart":"2020-01-06","worked":"a","didNotWork":"","nextFocus":""}]"""),
            new BackupRestoreContext { Workspace = _workspace, Character = _ => null, IsMerge = true, Json = Json, Live = live });
    }

    [Fact] public void should_restore_every_week_of_a_new_import() => _newImport.Events.Count().ShouldEqual(2);

    [Fact] public void should_report_the_restored_weeks() => _newImport.Summaries!.Single().Restored.ShouldEqual(2);

    [Fact] public void should_restore_only_the_selected_week_of_a_merge() => ((WeeklyReflectionSaved)_merge.Events.Single().Event).Reflection.WeekStart.ShouldEqual("2031-06-09");

    [Fact] public void should_refuse_a_reflection_that_is_not_a_week_start() => _invalid.Refusal.ShouldEqual("A weekly reflection is not something Forever Atlas would have exported, so nothing was imported.");

    [Fact] public void should_refuse_a_merge_that_outgrows_the_book() => _tooMany.Refusal.ShouldEqual("The weekly reflections section is not something Forever Atlas would have exported, so nothing was imported.");

    static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
