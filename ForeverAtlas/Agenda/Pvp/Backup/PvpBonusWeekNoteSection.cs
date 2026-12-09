using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Agenda.Pvp.Backup;

/// <summary>
/// The one holiday bonus week note: one value, taken or kept as a whole. Legacy: capture <c>PvpBonusWeekNoteExport.From</c>, restore
/// <c>WorkspaceImportPlan.AddPvpBonusWeekNote</c>, compare <c>WorkspaceMerge</c> (settings, content the note with its text trimmed).
/// </summary>
[Scoped]
public sealed class PvpBonusWeekNoteSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "pvpBonusWeekNote";

    // A singleton: the legacy list of caps has no row for it.
    public int MaximumEntries => 1;

    public IReadOnlyList<string> DependsOn => [];

    // Restore 430, compare 330; no admission, shape or typed check.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules => [];

    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.Settings)];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var note = await models.GetInstanceById<PvpBonusWeekNote>(context.Workspace.Value).WaitAsync(cancellationToken);
        return note is null ? null : JsonSerializer.SerializeToElement(new Row(note.ResetDate, note.Text), context.Json);
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<Row>(Reading(json));

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        value.Deserialize<Row>(Reading(side.Json)) is { } note
            ? [new(null, string.Empty, JsonSerializer.Serialize(note with { Text = note.Text?.Trim()! }, side.Json), JsonSerializer.SerializeToElement(note, side.Json))]
            : [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => selected.First().Value;

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (value.Deserialize<Row>(Reading(context.Json)) is not { } note) return new([], 0, string.Empty) { Summaries = [] };
        if (!Valid(note)) return new([], 0, string.Empty) { Refusal = $"The PvP bonus week note {Invalid}" };

        return new([new(context.Workspace, new PvpBonusWeekNoteSet(note.ResetDate, note.Text.Trim()))], 0, string.Empty);
    }

    static JsonSerializerOptions Reading(JsonSerializerOptions json) => new(json) { PropertyNameCaseInsensitive = true };

    // The file's shape of the note; a slice-local copy of the central export row.
    internal sealed record Row(string ResetDate, string Text);

    static bool Valid(Row note) => PvpBonusWeekNote.IsResetDate(note.ResetDate) &&
        note.Text is { Length: <= PvpBonusWeekNote.MaximumTextLength } && !string.IsNullOrWhiteSpace(note.Text);
}
