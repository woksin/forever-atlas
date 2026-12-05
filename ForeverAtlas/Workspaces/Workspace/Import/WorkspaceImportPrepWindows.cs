using ForeverAtlas.Agenda.EventPrep.Creating;
using ForeverAtlas.Agenda.EventPrep.Listing;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddPrepWindows()
        {
            if (export.PrepWindows is not { Length: > 0 } windows) return null;
            var ids = new HashSet<Guid>();
            if (windows.Length > PrepWindowBook.MaximumWindows || windows.Any(window => window is null || window.Id == Guid.Empty ||
                !ids.Add(window.Id) || window.Details is null || !window.Details.IsValid()))
                return $"The event prep window section {Invalid}";

            // Wanted items and calendar reports can change independently; the backup carries intent and copied provenance.
            foreach (var window in windows)
                Events.Add(new(workspace, new PrepWindowCreated(new(window.Id), window.Details.Normalized(window.Details.Calendar))));
            Sections.Add(new(WorkspaceImportSections.PrepWindows, windows.Length, 0));
            return null;
        }
    }
}
