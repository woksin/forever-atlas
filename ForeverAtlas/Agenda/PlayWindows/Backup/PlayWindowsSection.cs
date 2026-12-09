using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Agenda.PlayWindows.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Agenda.PlayWindows.Backup;

/// <summary>
/// The player's stated weekly play windows: the whole week taken or kept as one value, its destination the protected read of the merge
/// command. Legacy: capture <c>PlayWindowExport.From</c>, restore <c>WorkspaceImportPlan.AddPlayWindows</c>, compare <c>WorkspaceMerge</c>
/// (guarded setting, an empty array is no incoming value).
/// </summary>
[Scoped]
public sealed class PlayWindowsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "playWindows";

    public int MaximumEntries => PlayWindowRules.MaximumWindows;

    public IReadOnlyList<string> DependsOn => [];

    // Restore 540, compare 340; no admission, shape or typed check.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The legacy cap on the section's own array keeps its place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], MaximumEntries, WorkspaceBackupLegacy.CapOrder(Name))];

    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.GuardedSettings)];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var availability = await models.GetInstanceById<PlayWindowAvailability>(context.Workspace.Value).WaitAsync(cancellationToken);
        return From(availability) is { } windows ? JsonSerializer.SerializeToElement(windows, context.Json) : null;
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<Row[]>(Reading(json));

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The protected read stands in for the advisory snapshot; no read removes it.
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(From(reads.Get<PlayWindowAvailability>()) is { } windows ? JsonSerializer.SerializeToElement(windows, json) : null);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        value.Deserialize<Row[]>(Reading(side.Json)) is { Length: > 0 } windows
            ? [new(null, string.Empty, JsonSerializer.Serialize(Ordered(windows), side.Json), value)]
            : [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => selected.First().Value;

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (value.Deserialize<Row[]>(Reading(context.Json)) is not { Length: > 0 } windows) return new([], 0, string.Empty) { Summaries = [] };
        if (windows.Any(window => window is null) || PlayWindowRules.Problem(ToWindows(windows)) is not null)
            return new([], 0, string.Empty) { Refusal = $"The play windows {Invalid}" };

        // One event sets the week, but the summary counts the windows.
        return new([new(context.Workspace, new PlayWindowsSet(PlayWindowRules.Ordered(ToWindows(windows))))], 0, string.Empty)
            { Summaries = [new(Name, windows.Length, 0)] };
    }

    static JsonSerializerOptions Reading(JsonSerializerOptions json) => new(json) { PropertyNameCaseInsensitive = true };

    // The file's shape of one window; a slice-local copy of the central export row.
    internal sealed record Row(int Weekday, int StartMinute, int Minutes);

    static Row[]? From(PlayWindowAvailability? availability) =>
        availability is { Windows.Length: > 0 }
            ? [.. PlayWindowRules.Ordered(availability.Windows).Select(window => new Row(window.Weekday, window.StartMinute, window.Minutes))]
            : null;

    static Row[] Ordered(Row[] windows) =>
        [.. windows.Where(window => window is not null).OrderBy(window => window.Weekday).ThenBy(window => window.StartMinute)];

    static PlayWindow[] ToWindows(Row?[] windows) =>
        [.. windows.Where(window => window is not null).Select(window => new PlayWindow(window!.Weekday, window.StartMinute, window.Minutes))];
}
