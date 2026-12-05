using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workspaces.Workspace.Import;

/// <summary>
/// Sections of one workspace export file were merged into this workspace (ADR 0161). Recorded on the workspace with the
/// entries the merge added, so the same file's section is never merged a second time.
/// </summary>
/// <param name="Fingerprint">SHA-256 of the file's text.</param>
/// <param name="Sections">The sections the merge wrote entries for, with the choice the player made for each.</param>
[EventType("workspace-export-merged")]
public record WorkspaceExportMerged(string Fingerprint, WorkspaceMergedSection[] Sections);

/// <summary>One merged section of a file.</summary>
/// <param name="Section">Stable section code, see <see cref="WorkspaceImportSections"/>.</param>
/// <param name="Choice">What the player chose for the section.</param>
/// <param name="Entries">How many entries the merge wrote.</param>
/// <param name="Skipped">How many chosen entries were left out, for example for want of a character. While this is not zero the section can be merged again.</param>
public record WorkspaceMergedSection(string Section, WorkspaceMergeChoice Choice, int Entries, int Skipped = 0);

/// <summary>A file that was merged into the workspace.</summary>
/// <param name="Fingerprint">SHA-256 of the file's text.</param>
/// <param name="Sections">The sections that were merged with nothing left out. These are not merged again.</param>
/// <param name="MergedAt">When the file was last merged.</param>
/// <param name="Merges">How many merges of the file wrote something. It is part of the ids a later merge derives.</param>
public record WorkspaceMergedFile(string Fingerprint, string[] Sections, DateTimeOffset MergedAt, int Merges = 1);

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
        // A section that left entries out stays open, so those entries can be merged once what they wait for is there.
        var sections = merged.Sections.Where(section => section.Skipped == 0).Select(section => section.Section).ToArray();
        var earlier = current.Files.FirstOrDefault(file => file.Fingerprint == merged.Fingerprint);
        var file = new WorkspaceMergedFile(merged.Fingerprint, [.. (earlier?.Sections ?? []).Union(sections, StringComparer.Ordinal)], context.Occurred, (earlier?.Merges ?? 0) + 1);
        return current with { Files = [.. current.Files.Where(other => other.Fingerprint != merged.Fingerprint).Append(file).TakeLast(MaximumFiles)] };
    }

    public static WorkspaceMergeLedger? Reduce(WorkspaceDeleted deleted, WorkspaceMergeLedger? current) =>
        current is null ? null : current with { Files = [] };

    /// <summary>How many earlier merges of a file wrote something to this workspace.</summary>
    /// <param name="fingerprint">The file's fingerprint.</param>
    public int MergesOf(string fingerprint) => Files.FirstOrDefault(file => file.Fingerprint == fingerprint)?.Merges ?? 0;

    /// <summary>Whether a section of a file was merged into this workspace before with nothing left out.</summary>
    /// <param name="fingerprint">The file's fingerprint.</param>
    /// <param name="section">The section code.</param>
    public bool Holds(string fingerprint, string section) =>
        Files.Any(file => file.Fingerprint == fingerprint && file.Sections.Contains(section, StringComparer.Ordinal));
}
