using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Recap.WeeklyReview.Reflection.Backup;

/// <summary>The player's weekly reflections, restored by an import as the reflections the player saved.</summary>
[Scoped]
public sealed class WeeklyReflectionsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "weeklyReflections";

    public int MaximumEntries => WeeklyReflectionBook.MaximumWeeks;
    public IReadOnlyList<string> DependsOn => [];

    // Restored last; no admission, shape or typed slot. The legacy reader bound the array through the typed envelope (see Bind).
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of("weeklyReflections");

    // The legacy importer had no size cap for this section and the export never reported one.
    public IReadOnlyList<BackupCapRule> CapRules => [];

    public IEnumerable<ExportOverLimit> OverLimits(JsonElement captured) => [];

    public IReadOnlyList<BackupMergeGroup> MergeGroups => [new(Name, BackupMergeGroupKind.Entries, Cap: WeeklyReflectionBook.MaximumWeeks)];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var book = await models.GetInstanceById<WeeklyReflectionBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        return book?.Weeks is { Length: > 0 } weeks
            ? JsonSerializer.SerializeToElement(weeks.OrderBy(week => week.WeekStart, StringComparer.Ordinal).ToArray(), context.Json)
            : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The legacy envelope typed this property as an array of reflections, so any other shape made the file unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => _ = value.Deserialize<WeeklyReflection[]>(json);

    // The legacy merge compared the protected book the command read; an absent book is an absent value.
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(reads.Get<WeeklyReflectionBook>()?.Weeks is { } weeks ? JsonSerializer.SerializeToElement(weeks, json) : null);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. value.Deserialize<WeeklyReflection[]>(side.Json)!.Select(week =>
            new BackupEntry(null, week.WeekStart, JsonSerializer.Serialize(week, side.Json), JsonSerializer.SerializeToElement(week, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var weeks = value.Deserialize<WeeklyReflection[]>(context.Json) ?? [];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var week in weeks)
            if (week is not { } || !week.IsValid() || !seen.Add(week.WeekStart))
                return Refused($"A weekly reflection {Invalid}");

        // A merge keeps the weeks the destination holds, so the book may not outgrow its cap once the chosen weeks are added.
        var held = context.IsMerge && context.Live is { ValueKind: JsonValueKind.Array } live
            ? (live.Deserialize<WeeklyReflection[]>(context.Json) ?? []).Select(week => week.WeekStart)
            : [];
        if (seen.Union(held, StringComparer.Ordinal).Count() > WeeklyReflectionBook.MaximumWeeks) return Refused($"The weekly reflections section {Invalid}");

        var events = new List<EventForEventSourceId>();
        foreach (var week in weeks.OrderBy(week => week.WeekStart, StringComparer.Ordinal))
        {
            events.Add(new(context.Workspace, new WeeklyReflectionSaved(week)));
            if (context.CheckEventBudget(events.Count) is { } tooMany) return Refused(tooMany);
        }

        return new(events, 0, "weeklyReflectionUnavailable") { Summaries = weeks.Length > 0 ? [new(Name, weeks.Length, 0)] : [] };
    }

    static BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);
}

