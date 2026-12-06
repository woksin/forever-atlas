using ForeverAtlas.Recap.WeeklyReview.Reflection;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddWeeklyReflections()
        {
            if (export.WeeklyReflections is not { Length: > 0 } weeks) return null;
            if (weeks.Length > WeeklyReflectionBook.MaximumWeeks || weeks.Any(week => week is null || !week.IsValid()) ||
                weeks.Select(week => week.WeekStart).Distinct(StringComparer.Ordinal).Count() != weeks.Length)
                return $"The weekly reflections section {Invalid}";

            foreach (var week in weeks) Events.Add(new(workspace, new WeeklyReflectionSaved(week)));
            Sections.Add(new(WorkspaceImportSections.WeeklyReflections, weeks.Length, 0));
            return null;
        }
    }
}
