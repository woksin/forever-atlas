using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan.given;

/// <summary>A discovered section whose restore, bind and checks are scripted by the spec, and that counts what it was asked to do.</summary>
/// <param name="name">The section's property name.</param>
/// <param name="restore">What its restore plans; null plans nothing.</param>
/// <param name="position">Where it sits; by default it restores only.</param>
sealed class a_scripted_backup_section(string name, Func<BackupSectionPlan>? restore = null, WorkspaceBackupPosition? position = null) : IWorkspaceBackupSection
{
    /// <summary>How often the section was bound.</summary>
    public int Bound { get; private set; }

    /// <summary>How often the section was asked to check its typed value.</summary>
    public int Typed { get; private set; }

    /// <summary>How often the section was restored.</summary>
    public int Restored { get; private set; }

    /// <summary>Whether binding refuses the file as unreadable.</summary>
    public bool Unbindable { get; init; }

    /// <summary>How many events the section asks room for before it plans any; it refuses when there is none.</summary>
    public int EventsAskedFor { get; init; }

    /// <summary>Whether the raw shape check refuses a value that is not an array.</summary>
    public bool ShapeChecked { get; init; }

    public string Name => name;
    public int MaximumEntries => int.MaxValue;
    public IReadOnlyList<string> DependsOn => [];
    public WorkspaceBackupPosition Position => position ?? new(Restore: 700, Compare: -1, Shape: ShapeChecked ? 5 : -1, Typed: 5, NotMerged: 10);
    /// <summary>The merge groups the section declares; a section with groups also needs a compare slot in its position.</summary>
    public IReadOnlyList<BackupMergeGroup> Groups { get; init; } = [];

    public IReadOnlyList<BackupMergeGroup> MergeGroups => Groups;

    public Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken) => Task.FromResult<JsonElement?>(null);

    public void Bind(JsonElement value, JsonSerializerOptions json)
    {
        Bound++;
        if (Unbindable) throw new JsonException("scripted");
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase)
    {
        if (phase == BackupValidationPhase.Typed) Typed++;
        return phase == BackupValidationPhase.Shape && value.ValueKind != JsonValueKind.Array ? "The scripted section must be an array." : null;
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];
    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<int>());

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        Restored++;
        if (context.CheckEventBudget(EventsAskedFor) is { } refusal) return new([], 0, string.Empty) { Refusal = refusal };
        return restore?.Invoke() ?? new([], 0, string.Empty);
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);
}
