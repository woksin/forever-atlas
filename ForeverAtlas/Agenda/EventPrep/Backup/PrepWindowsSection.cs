using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Agenda.EventPrep.Creating;
using ForeverAtlas.Agenda.EventPrep.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Agenda.EventPrep.Backup;

/// <summary>
/// The saved event prep windows. Legacy: capture <c>PrepWindowExport.From</c>, restore <c>WorkspaceImportPlan.AddPrepWindows</c>,
/// compare <c>WorkspaceMerge</c> prep window rows (keyed by the window id, content the normalized details, capped).
/// </summary>
[Scoped]
public sealed class PrepWindowsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "prepWindows";

    public int MaximumEntries => PrepWindowBook.MaximumWindows;

    public IReadOnlyList<string> DependsOn => [];

    // Restore 450, compare 550; no admission, shape or typed check.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy list of raw caps has no row for it; the count is checked in the restore.
    public IReadOnlyList<BackupCapRule> CapRules => [];

    // The legacy export never reported this section as over a limit.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, PrepWindowBook.MaximumWindows) { Placement = BackupRowPlacement.Keyed }];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var book = await models.GetInstanceById<PrepWindowBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        return From(book) is { } windows ? JsonSerializer.SerializeToElement(windows, context.Json) : null;
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<Row[]>(Reading(json));

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<Row[]>(Reading(side.Json)) ?? []).Where(window => window?.Details is not null).Select(window => new BackupEntry(
            null, window.Id.ToString("N"), JsonSerializer.Serialize(window.Details.Normalized(window.Details.Calendar), side.Json),
            JsonSerializer.SerializeToElement(window, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (value.Deserialize<Row[]>(Reading(context.Json)) is not { Length: > 0 } windows) return new([], 0, string.Empty) { Summaries = [] };

        var ids = new HashSet<Guid>();
        if (windows.Length > PrepWindowBook.MaximumWindows || windows.Any(window => window is null || window.Id == Guid.Empty ||
            !ids.Add(window.Id) || window.Details is null || !window.Details.IsValid()))
            return new([], 0, string.Empty) { Refusal = $"The event prep window section {Invalid}" };

        // Wanted items and calendar reports can change independently; the backup carries intent and copied provenance.
        EventForEventSourceId[] events =
            [.. windows.Select(window => new EventForEventSourceId(context.Workspace, new PrepWindowCreated(new(window.Id), window.Details.Normalized(window.Details.Calendar))))];
        return new(events, 0, string.Empty);
    }

    static JsonSerializerOptions Reading(JsonSerializerOptions json) => new(json) { PropertyNameCaseInsensitive = true };

    // The file's shape of one window; a slice-local copy of the central export row.
    internal sealed record Row(Guid Id, PrepWindowDetails Details);

    static Row[]? From(PrepWindowBook? book) => book?.Windows is { Length: > 0 } windows
        ? [.. windows.OrderBy(window => window.Id.Value).Select(window => new Row(window.Id.Value, window.Details))]
        : null;
}
