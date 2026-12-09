using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Collections.Goals.Marking;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Collections.Goals.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Collections.Goals.Backup;

/// <summary>An open collection target with its manual acquired mark, as the backup file holds it. A copy of the central export row.</summary>
internal sealed record CollectionGoalBackup(CollectionKind Kind, int CollectibleId, int BlockMinutes, int? SharedRun, DateTimeOffset? ManuallyAcquiredAt)
{
    internal static CollectionGoalBackup From(CollectionTarget target) =>
        new(target.Kind, target.CollectibleId.Value, target.BlockMinutes, target.SharedRun, target.ManuallyAcquiredAt);
}

/// <summary>
/// The open collection targets of the workspace. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.AddCollectionGoals</c> and the collection rows of <c>WorkspaceMerge</c>).
/// </summary>
[Scoped]
public sealed class CollectionGoalsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.CollectionGoals;

    public int MaximumEntries => WorkspaceImportLimits.MaxCollectionGoals;

    public IReadOnlyList<string> DependsOn => [];

    // Restore step 120, compare 150.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], WorkspaceImportLimits.MaxCollectionGoals, WorkspaceBackupLegacy.CapOrder("collectionGoals"))];

    // Rows carry no character; they are matched by kind and collectible.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, WorkspaceImportLimits.MaxCollectionGoals) { Placement = BackupRowPlacement.Keyed }];

    // The legacy export reported no limit for this section.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var book = await models.GetInstanceById<CollectionGoalBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        var goals = Export(book);
        return goals.Length == 0 ? null : JsonSerializer.SerializeToElement(goals, context.Json);
    }

    // Binds as the legacy deserialization of the file did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The merge compares against the protected read of the book, as the legacy overlay did (an absent book is an empty array).
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(JsonSerializer.SerializeToElement(Export(reads.Get<CollectionGoalBook>()), json));

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [.. (Read(value, side.Json) ?? []).Select(goal => new BackupEntry(null,
        Text(goal.Kind, goal.CollectibleId),
        Text(goal.BlockMinutes, goal.SharedRun, goal.ManuallyAcquiredAt is not null),
        JsonSerializer.SerializeToElement(goal, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var goals = Read(value, context.Json) ?? [];
        if (goals.Length > WorkspaceImportLimits.MaxCollectionGoals) return Refused($"The collection goals section {Invalid}");
        var workspace = context.Workspace;
        var validator = new SetCollectionGoalValidator();
        var seen = new HashSet<(CollectionKind, int)>();
        var events = new List<EventForEventSourceId>();
        foreach (var goal in goals)
        {
            if (goal is null || !seen.Add((goal.Kind, goal.CollectibleId))) return Refused($"A collection goal {Invalid}");
            var set = new SetCollectionGoal(workspace, goal.Kind, goal.CollectibleId, new(goal.BlockMinutes),
                goal.SharedRun is { } run ? new(run) : null);
            if (!validator.Validate(set).IsValid || !set.Handle(new CollectionGoalBook(workspace, [], false)).TryGetResult(out var recorded))
                return Refused($"A collection goal {Invalid}");
            events.Add(new(workspace, recorded));
            if (goal.ManuallyAcquiredAt is { } acquiredAt)
                events.Add(At(new(workspace, new CollectionProgressMarked(goal.Kind, goal.CollectibleId, true)), acquiredAt));
        }

        // The legacy row counts the goals, not the events (a mark is a second event of its goal).
        return new(events, 0, string.Empty) { Summaries = goals.Length > 0 ? [new(Name, goals.Length, 0)] : [] };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    static CollectionGoalBackup[] Export(CollectionGoalBook? book) =>
        [.. (book?.Targets ?? []).OrderBy(target => target.Kind).ThenBy(target => target.CollectibleId.Value).Select(CollectionGoalBackup.From)];

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

    // Entered text keeps the time it was entered, as the read models show it.
    static EventForEventSourceId At(EventForEventSourceId @event, DateTimeOffset occurred) =>
        new(@event.EventSourceId, @event.Event) { Occurred = occurred };

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    // The file's reader binds names without regard to case.
    static CollectionGoalBackup[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<CollectionGoalBackup[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
