using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Import;

/// <summary>
/// Sections of one workspace export file were merged into this workspace (ADR 0161). Recorded on the workspace with the
/// entries the merge added, so the same file's section is never merged a second time.
/// </summary>
/// <param name="Fingerprint">SHA-256 of the file's text.</param>
/// <param name="Sections">The sections the merge wrote entries for, with the choice the player made for each.</param>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-export-merged")]
public record WorkspaceExportMerged(string Fingerprint, WorkspaceMergedSection[] Sections);

/// <summary>One merged section of a file.</summary>
/// <param name="Section">Stable section code, see <see cref="WorkspaceImportSections"/>.</param>
/// <param name="Choice">What the player chose for the section.</param>
/// <param name="Entries">How many entries the merge wrote.</param>
/// <param name="Skipped">How many chosen entries were left out, for example for want of a character. They are not merged later from this file: the player adds them by hand, or merges a new export.</param>
public record WorkspaceMergedSection(string Section, WorkspaceMergeChoice Choice, int Entries, int Skipped = 0);

/// <summary>A file that was merged into the workspace.</summary>
/// <param name="Fingerprint">SHA-256 of the file's text.</param>
/// <param name="Sections">The sections a merge of the file wrote an entry for. These are closed for the file and are not merged again.</param>
/// <param name="MergedAt">When the file was last merged.</param>
public record WorkspaceMergedFile(string Fingerprint, string[] Sections, DateTimeOffset MergedAt);

/// <summary>
/// Which export files were merged into a workspace, newest last. The merge reads it to make a repeated merge of the
/// same file record nothing.
/// </summary>
[ReadModel]
public record WorkspaceMergeLedger(WorkspaceId Id, WorkspaceMergedFile[] Files)
{
    /// <summary>Files remembered. Past this the oldest is forgotten and could be merged again.</summary>
    public const int MaximumFiles = 500;

    public static WorkspaceMergeLedger Reduce(WorkspaceExportMerged merged, WorkspaceMergeLedger? current, EventContext context)
    {
        current ??= new(new(Guid.Parse(context.EventSourceId.Value)), []);
        // One written entry closes the section for the file, also when other entries of it were left out: there is no
        // partial retry, so an id derived from the file is only ever written once. A section that wrote nothing stays open.
        var sections = merged.Sections.Where(section => section.Entries > 0).Select(section => section.Section).ToArray();
        var earlier = current.Files.FirstOrDefault(file => file.Fingerprint == merged.Fingerprint);
        var file = new WorkspaceMergedFile(merged.Fingerprint, [.. (earlier?.Sections ?? []).Union(sections, StringComparer.Ordinal)], context.Occurred);
        return current with { Files = [.. current.Files.Where(other => other.Fingerprint != merged.Fingerprint).Append(file).TakeLast(MaximumFiles)] };
    }

    public static WorkspaceMergeLedger? Reduce(WorkspaceDeleted deleted, WorkspaceMergeLedger? current) =>
        current is null ? null : current with { Files = [] };

    /// <summary>Whether a merge of a file wrote an entry of a section to this workspace before.</summary>
    /// <param name="fingerprint">The file's fingerprint.</param>
    /// <param name="section">The section code.</param>
    public bool Holds(string fingerprint, string section) =>
        Files.Any(file => file.Fingerprint == fingerprint && file.Sections.Contains(section, StringComparer.Ordinal));
}
