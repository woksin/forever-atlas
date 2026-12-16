using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.DependencyInjection;
using ForeverAtlas.Characters.Journal.InGame;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Characters.Journal.Backup;

/// <summary>Only private full backups include this workspace-wide receipt history, which retains keys for deleted notes and notes from unselected characters.</summary>
[Scoped]
public sealed class QuickNoteReceiptsSection(IEventLog eventLog, IEventTypes eventTypes) : IWorkspaceBackupSection
{
    const string Invalid = "The in-game journal receipt history is not something Forever Atlas would have exported, so nothing was imported.";
    const int KeysPerEvent = 1024;

    public string Name => "quickNoteReceipts";
    public int MaximumEntries => 50_000;
    public IReadOnlyList<string> DependsOn => [];
    public WorkspaceBackupPosition Position => new(Restore: 590, Compare: -1, Shape: 1000, NotMerged: 130);
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        if (context.Audience != BackupAudience.PrivateExport || context.Characters.Any(character => !context.SelectedCharacterIds.Contains(character.Id))) return null;
        var keys = new HashSet<Guid>();
        await foreach (var key in new QuickNoteReceiptHistory(eventLog, eventTypes).All(context.Workspace, cancellationToken))
        {
            keys.Add(key.Value);
            // The extra row makes the export fail its normal cap check; an incomplete receipt file is never returned.
            if (keys.Count > MaximumEntries) break;
        }
        return keys.Count == 0 ? null : JsonSerializer.SerializeToElement(keys.Order());
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) =>
        value.ValueKind == JsonValueKind.Null || Read(value) is not null ? null : Invalid;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<Guid>());

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (context.IsMerge) return new([], 0, string.Empty);
        if (Read(value) is not { } keys) return new([], 0, string.Empty) { Refusal = Invalid };
        return new([.. keys.Chunk(KeysPerEvent).Select(chunk => new EventForEventSourceId(context.Workspace,
            new QuickNoteReceiptsRestored([.. chunk.Select(value => new QuickNoteSourceKey(value))])))], 0, string.Empty);
    }

    HashSet<Guid>? Read(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() > MaximumEntries) return null;
        var keys = new HashSet<Guid>();
        foreach (var element in value.EnumerateArray())
            if (ReadKey(element) is not { } key || !keys.Add(key)) return null;
        return keys;
    }

    static Guid? ReadKey(JsonElement element) => element.ValueKind == JsonValueKind.String && element.TryGetGuid(out var key) && key != Guid.Empty
        ? key : null;

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);
}
