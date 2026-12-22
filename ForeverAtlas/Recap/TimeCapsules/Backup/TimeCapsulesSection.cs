using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Recap.TimeCapsules.Backup;

/// <summary>Private notes belong in the owner's backup, not in general-purpose export snapshots.</summary>
[Scoped]
public sealed class TimeCapsulesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "The time capsules section is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "timeCapsules";
    public int MaximumEntries => TimeCapsuleBook.MaximumCapsules;
    public IReadOnlyList<string> DependsOn => ["characterIdentities", "characterIdentityDecisions"];
    public WorkspaceBackupPosition Position => new(580, 590);
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.Entries, Cap: MaximumEntries)];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        if (context.IsDemo || context.Audience is not (BackupAudience.PrivateExport or BackupAudience.StoredBackup)) return null;
        return BackupValue(await models.GetInstanceById<TimeCapsuleBook>(context.Workspace.Value).WaitAsync(cancellationToken), context.Json);
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json)
    {
        if (!Valid(Read(value, json))) throw new JsonException(Invalid);
    }

    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) => new(BackupValue(reads.Get<TimeCapsuleBook>(), json));

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. Read(value, side.Json).Select(capsule => new BackupEntry(null, capsule.Id.Value.ToString("N"),
            JsonSerializer.Serialize(capsule, side.Json), JsonSerializer.SerializeToElement(capsule, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var capsules = Read(value, context.Json);
        if (!Valid(capsules)) return Refused(Invalid);
        var held = context.IsMerge && context.Live is { } live ? Read(live, context.Json).Select(capsule => capsule.Id) : [];
        if (capsules.Select(capsule => capsule.Id).Union(held).Count() > MaximumEntries) return Refused(Invalid);
        if (context.CheckEventBudget(capsules.Length) is { } tooMany) return Refused(tooMany);

        var events = capsules.Select(capsule => new EventForEventSourceId(context.Workspace, new TimeCapsuleSealed(Remap(capsule, context)))).ToArray();
        return new(events, 0, "") { Summaries = capsules.Length > 0 ? [new(Name, capsules.Length, 0)] : [] };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static TimeCapsule Remap(TimeCapsule capsule, BackupRestoreContext context) =>
        capsule.LevelTarget is { CharacterId: { } source } target
            ? capsule with { LevelTarget = target with { CharacterId = context.Entered(source.Value) } }
            : capsule;

    static JsonElement? BackupValue(TimeCapsuleBook? book, JsonSerializerOptions json) =>
        book?.Capsules is { Length: > 0 } capsules ? JsonSerializer.SerializeToElement(capsules, json) : null;

    static TimeCapsule[] Read(JsonElement value, JsonSerializerOptions json) => value.Deserialize<TimeCapsule[]>(json) ?? [];

    static bool Valid(TimeCapsule[] capsules) => capsules.Length <= TimeCapsuleBook.MaximumCapsules &&
        capsules.All(capsule => capsule?.IsValid() == true) && capsules.Select(capsule => capsule.Id).Distinct().Count() == capsules.Length;

    static BackupSectionPlan Refused(string text) => new([], 0, "") { Refusal = text };
}
