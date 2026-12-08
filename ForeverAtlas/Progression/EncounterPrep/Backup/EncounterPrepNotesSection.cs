using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.EncounterPrep.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Progression.EncounterPrep.Backup;

/// <summary>
/// The encounter prep notes the player wrote. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddEncounterPrepNotes</c>, <c>WorkspaceMerge</c> encounter prep rows and <c>EncounterPrepNoteBackup</c>).
/// </summary>
[Scoped]
public sealed class EncounterPrepNotesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    // The legacy reader binds names without regard to case (WorkspaceImportFile phase 2).
    static readonly JsonSerializerOptions Reading = new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };

    public string Name => "encounterPrepNotes";

    // Legacy EncounterPrepBook.MaximumEntries.
    public int MaximumEntries => EncounterPrepBook.MaximumEntries;

    public IReadOnlyList<string> DependsOn => [];

    // Restore 500, compare 490, typed validity 90; no admission and no raw shape check.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy cap on the section's own array keeps its place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], MaximumEntries, WorkspaceBackupLegacy.CapOrder(Name))];

    // The merge compares entries and counts them against the legacy cap.
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.Entries, MaximumEntries)];

    // The legacy export reported no limit for this section.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var book = await models.GetInstanceById<EncounterPrepBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        return book?.Entries is { Length: > 0 } notes
            ? JsonSerializer.SerializeToElement(notes.OrderBy(note => note.Key.Id(), StringComparer.Ordinal).ToArray(), context.Json)
            : null;
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<EncounterPrepNote[]>(Reading);

    public string? Validate(JsonElement value, BackupValidationPhase phase) =>
        phase == BackupValidationPhase.Typed && Notes(value) is { } notes && !Valid(notes)
            ? "The file contains invalid or duplicate encounter prep notes."
            : null;

    // Rows are keyed by the trimmed key and compared by their trimmed text.
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (Notes(value) ?? []).Select(note => new BackupEntry(
            null, note.Key.Trimmed().Id(), note.Trimmed().Text, JsonSerializer.SerializeToElement(note, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        // The legacy step did nothing for an empty array: no events and no summary row.
        if (Notes(value) is not { Length: > 0 } notes) return new([], 0, Name) { Summaries = [] };
        if (!Valid(notes)) return new([], 0, Name) { Refusal = $"The encounter prep notes section {Invalid}" };

        var workspace = context.Workspace;
        EventForEventSourceId[] events =
            [.. notes.Select(note => new EventForEventSourceId(workspace, new EncounterPrepNoteSaved(workspace, note.Trimmed())))];
        return new(events, 0, Name) { Summaries = [new(Name, notes.Length, 0)] };
    }

    static EncounterPrepNote[]? Notes(JsonElement value) => value.Deserialize<EncounterPrepNote[]>(Reading);

    // Legacy EncounterPrepNoteBackup.Valid.
    static bool Valid(EncounterPrepNote[] notes)
    {
        var seen = new HashSet<EncounterPrepKey>();
        return notes.Length <= EncounterPrepBook.MaximumEntries && notes.All(note => note is not null && note.IsValid() &&
            seen.Add(note.Key.Trimmed().Identity()));
    }
}
