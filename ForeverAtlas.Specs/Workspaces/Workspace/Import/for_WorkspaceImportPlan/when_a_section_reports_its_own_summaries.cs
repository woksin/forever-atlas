using System.Text;
using System.Text.Json;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan;

public class when_a_section_reports_its_own_summaries : given.an_exported_workspace
{
    const string Missing = "scriptedMissing";

    WorkspaceImportPlan? Planned(params given.a_scripted_backup_section[] sections)
    {
        var export = _export with { FeatureSections = new(_export.FeatureSections, _export.FeatureSections.Comparer) };
        foreach (var section in sections) export.FeatureSections[section.Name] = JsonSerializer.SerializeToElement(new[] { 1 });
        var content = Encoding.UTF8.GetString(WorkspaceBackupFile.Encode(export, Options));
        return WorkspaceImportFile.Read(content, Options, out _, BackupOwnerCatalog.With(sections)) is { } document
            ? WorkspaceImportPlan.Build(document, "Restored", out _)
            : null;
    }

    [Fact]
    public void should_add_the_rows_verbatim_including_a_group_row()
    {
        const string Group = "scriptedA.rows";
        var plan = Planned(new given.a_scripted_backup_section("scriptedA", () => new([], 0, Missing) { Summaries = [new("scriptedA", 2, 0), new(Group, 1, 0)] }, new(Restore: 700, Compare: 700))
        {
            Groups = [new(Group, BackupMergeGroupKind.Entries)]
        });

        plan!.Sections.Where(row => row.Section is "scriptedA" or Group).Select(row => (row.Section, row.Restored)).ShouldEqualInOrder(("scriptedA", 2), (Group, 1));
    }

    [Fact]
    public void should_add_no_row_for_zero_rows()
    {
        var plan = Planned(new given.a_scripted_backup_section("scriptedA", () => new([], 0, Missing) { Summaries = [] }));

        plan!.Sections.Any(row => row.Section == "scriptedA").ShouldBeFalse();
    }

    [Fact]
    public void should_add_a_row_that_skips_entries_with_its_own_logical_counts()
    {
        var plan = Planned(new given.a_scripted_backup_section("scriptedA", () => new([], 0, Missing) { Summaries = [new("scriptedA", 3, 2)] }));

        plan!.Sections.Single(row => row.Section == "scriptedA").ShouldEqual(new WorkspaceImportSection("scriptedA", 3, 2));
    }

    [Fact]
    public void should_add_each_explicit_warning_code_with_its_count_and_no_implicit_missing_reference()
    {
        var plan = Planned(new given.a_scripted_backup_section("scriptedA", () => new([], 4, Missing)
        {
            Summaries = [new("scriptedA", 1, 4)],
            Warnings = new Dictionary<string, int> { ["scriptedNotFound"] = 3, ["scriptedRetired"] = 1, ["scriptedNone"] = 0 }
        }));

        plan!.Warnings.ToDictionary(warning => warning.Code, warning => warning.Count)
            .ShouldEqual(new Dictionary<string, int> { ["scriptedNotFound"] = 3, ["scriptedRetired"] = 1 });
    }

    [Fact]
    public void should_add_no_warning_for_skipped_entries_without_an_explicit_warning()
    {
        var plan = Planned(new given.a_scripted_backup_section("scriptedA", () => new([], 2, Missing) { Summaries = [new("scriptedA", 1, 2)] }));

        plan!.Warnings.Any(warning => warning.Code == Missing).ShouldBeFalse();
    }

    [Fact]
    public void should_keep_the_default_row_and_missing_reference_warning_without_summaries()
    {
        var plan = Planned(new given.a_scripted_backup_section("scriptedA", () => new([], 2, Missing)));

        (plan!.Sections.Single(row => row.Section == "scriptedA"), plan.Warnings.Single(warning => warning.Code == Missing).Count)
            .ShouldEqual((new WorkspaceImportSection("scriptedA", 0, 2), 2));
    }

    [Fact]
    public void should_refuse_a_row_with_a_negative_count() =>
        Catch.Exception(() => Planned(new given.a_scripted_backup_section("scriptedA", () => new([], 0, Missing) { Summaries = [new("scriptedA", 1, -1)] })))
            .ShouldBeOfExactType<InvalidOperationException>();

    [Fact]
    public void should_refuse_a_row_that_names_another_section() =>
        Catch.Exception(() => Planned(new given.a_scripted_backup_section("scriptedA", () => new([], 0, Missing) { Summaries = [new("somethingElse", 1, 0)] })))
            .ShouldBeOfExactType<InvalidOperationException>();

    [Fact]
    public void should_add_up_the_warnings_of_two_sections()
    {
        var plan = Planned(
            new given.a_scripted_backup_section("scriptedA", () => new([], 0, Missing) { Warnings = new Dictionary<string, int> { ["shared"] = 2 } }),
            new given.a_scripted_backup_section("scriptedB", () => new([], 3, Missing) { Warnings = new Dictionary<string, int> { ["shared"] = 1 } }));

        plan!.Warnings.ToDictionary(warning => warning.Code, warning => warning.Count).ShouldEqual(new Dictionary<string, int> { ["shared"] = 3, [Missing] = 3 });
    }
}
