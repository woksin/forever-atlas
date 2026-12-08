namespace ForeverAtlas.Workspaces.Workspace.Backup;

/// <summary>Where a section sits in each ordered phase of the legacy backup flow. A section copies the numbers of the
/// legacy step it replaces (see <see cref="WorkspaceBackupLegacy"/>), so released sections run exactly where the central
/// code ran them. Every value is a multiple of ten so a discovered section can sit between two legacy steps; -1 means the
/// section takes no part in that phase.</summary>
/// <param name="Restore">Order of the restore step; also orders capture and export limits. Must be greater than the Restore of every dependency that has one.</param>
/// <param name="Compare">Order of the merge comparison and planning step.</param>
/// <param name="Admission">Order of the merge admission check.</param>
/// <param name="Shape">Order of the raw-shape validation, before the file is deserialized.</param>
/// <param name="Typed">Order of the validity check after the file is deserialized.</param>
/// <param name="NotMerged">Order among the sections a merge reports as not merged; such a section declares no merge groups.</param>
public readonly record struct WorkspaceBackupPosition(int Restore, int Compare, int Admission = WorkspaceBackupPosition.NotApplicable,
    int Shape = WorkspaceBackupPosition.NotApplicable, int Typed = WorkspaceBackupPosition.NotApplicable, int NotMerged = WorkspaceBackupPosition.NotApplicable)
{
    /// <summary>The section takes no part in the phase.</summary>
    public const int NotApplicable = -1;
}
