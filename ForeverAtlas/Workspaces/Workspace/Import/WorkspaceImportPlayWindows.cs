using ForeverAtlas.Agenda.PlayWindows;
using ForeverAtlas.Agenda.PlayWindows.Setting;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddPlayWindows()
        {
            if (export.PlayWindows is not { Length: > 0 } windows) return null;
            if (windows.Any(window => window is null) || PlayWindowRules.Problem(PlayWindowExport.ToWindows(windows)) is not null)
                return $"The play windows {Invalid}";

            Events.Add(new(workspace, new PlayWindowsSet(PlayWindowRules.Ordered(PlayWindowExport.ToWindows(windows)))));
            Sections.Add(new(WorkspaceImportSections.PlayWindows, windows.Length, 0));
            return null;
        }
    }
}
