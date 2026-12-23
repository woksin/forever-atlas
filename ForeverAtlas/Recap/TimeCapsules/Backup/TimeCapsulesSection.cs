using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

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
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.Entries, Cap: MaximumEntries) { Placement = BackupRowPlacement.Keyed }];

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
        [.. Read(value, side.Json).Select(capsule => new BackupEntry(capsule.LevelTarget?.CharacterId?.Value, capsule.Id.Value.ToString("N"),
            JsonSerializer.Serialize(capsule, side.Json), JsonSerializer.SerializeToElement(capsule, side.Json)))];

    public void Matched(string group, BackupMatchRows rows)
    {
        for (var index = 0; index < rows.Rows.Count; index++)
        {
            var row = rows.Rows[index];
            if (row is not { State: BackupMatchState.Conflicting, Incoming.Character: { } source, Live: { } live } ||
                rows.Lands(source).LiveId is not { } landed) continue;
            var incoming = row.Incoming.Value.Deserialize<TimeCapsule>(rows.Json)!;
            if (WithCharacter(incoming, new(landed)) == live.Value.Deserialize<TimeCapsule>(rows.Json))
                rows.Mark(index, BackupMatchState.Identical);
        }
    }

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var capsules = Read(value, context.Json);
        if (!Valid(capsules)) return Refused(Invalid);
        var accepted = capsules.Select(capsule => Remap(capsule, context)).OfType<TimeCapsule>().ToArray();
        var held = context.IsMerge && context.Live is { } live ? Read(live, context.Json).Select(capsule => capsule.Id) : [];
        if (accepted.Select(capsule => capsule.Id).Union(held).Count() > MaximumEntries) return Refused(Invalid);
        if (context.CheckEventBudget(accepted.Length) is { } tooMany) return Refused(tooMany);

        var events = accepted.Select(capsule => new EventForEventSourceId(context.Workspace, new TimeCapsuleSealed(capsule))).ToArray();
        return new(events, capsules.Length - accepted.Length, WorkspaceImportWarnings.TimeCapsuleCharacterNotFound)
        {
            Summaries = capsules.Length == 0 ? [] : null
        };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static TimeCapsule? Remap(TimeCapsule capsule, BackupRestoreContext context)
    {
        if (capsule.LevelTarget?.CharacterId is not { } source) return capsule;
        var character = context.Entered(source.Value);
        return context.IsMerge && character is null ? null : WithCharacter(capsule, character);
    }

    static TimeCapsule WithCharacter(TimeCapsule capsule, CharacterId? character) =>
        capsule with { LevelTarget = capsule.LevelTarget! with { CharacterId = character } };

    static JsonElement? BackupValue(TimeCapsuleBook? book, JsonSerializerOptions json) =>
        book?.Capsules is { Length: > 0 } capsules ? JsonSerializer.SerializeToElement(capsules, json) : null;

    static TimeCapsule[] Read(JsonElement value, JsonSerializerOptions json) => value.Deserialize<TimeCapsule[]>(json) ?? [];

    static bool Valid(TimeCapsule[] capsules) => capsules.Length <= TimeCapsuleBook.MaximumCapsules &&
        capsules.All(capsule => capsule?.IsValid() == true) && capsules.Select(capsule => capsule.Id).Distinct().Count() == capsules.Length;

    static BackupSectionPlan Refused(string text) => new([], 0, "") { Refusal = text };
}
