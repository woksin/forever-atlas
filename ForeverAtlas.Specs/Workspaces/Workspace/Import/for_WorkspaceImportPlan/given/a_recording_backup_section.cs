using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Specs.Workspaces.Workspace.Import.for_WorkspaceImportPlan.given;

/// <summary>A discovered section that records the context it restores with, restores nothing and refuses nothing.</summary>
/// <param name="name">The section's property name.</param>
/// <param name="capRules">The size caps it declares.</param>
/// <param name="position">Where it sits; by default it takes part in restore only.</param>
sealed class a_recording_backup_section(string name, IReadOnlyList<BackupCapRule>? capRules = null, WorkspaceBackupPosition? position = null) : IWorkspaceBackupSection
{
    public BackupRestoreContext? Context { get; private set; }

    /// <summary>The serializer options the reader bound the section with.</summary>
    public JsonSerializerOptions? BoundWith { get; private set; }

    /// <summary>What the event budget answered when the section restored with no events pending.</summary>
    public string? BudgetBefore { get; private set; }

    /// <summary>What the event budget answered when the section asked for a whole import's worth of events.</summary>
    public string? BudgetOver { get; private set; }

    public string Name => name;
    public int MaximumEntries => int.MaxValue;
    public IReadOnlyList<string> DependsOn => [];
    public WorkspaceBackupPosition Position => position ?? new(Restore: 260, Compare: -1, NotMerged: 10);
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];
    public IReadOnlyList<BackupCapRule> CapRules => capRules ?? [];

    public Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken) => Task.FromResult<JsonElement?>(null);
    public void Bind(JsonElement value, JsonSerializerOptions json) => BoundWith = json;
    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];
    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<int>());

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        Context = context;
        BudgetBefore = context.CheckEventBudget(0);
        BudgetOver = context.CheckEventBudget(int.MaxValue / 2);
        return new([], 0, string.Empty);
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);
}
