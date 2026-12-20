using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Today.Challenges.Accepting;
using ForeverAtlas.Today.Challenges.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;

namespace ForeverAtlas.Today.Challenges.Backup;

/// <summary>Restores accepted decisions into a new workspace; merge never combines two weekly quotas.</summary>
public sealed class ChallengesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "The file contains invalid, duplicate, or oversized weekly challenges.";
    static readonly JsonSerializerOptions _validationJson = new(JsonSerializerDefaults.Web);

    public string Name => "weeklyChallenges";
    public int MaximumEntries => 10_000;
    public IReadOnlyList<string> DependsOn => [];
    public WorkspaceBackupPosition Position => new(Restore: 620, Compare: -1, Shape: 1030, NotMerged: 160);
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        if (context.Audience == BackupAudience.MergeSnapshot || context.IsDemo) return null;
        var history = await models.GetInstanceById<AcceptedChallenges>(context.Workspace.Value).WaitAsync(cancellationToken);
        var rows = history?.Entries.Where(row => row.CharacterId is null || context.SelectedCharacterIds.Contains(row.CharacterId.Value))
            .Select(row => new BackupChallenge(row.ChallengeId.Value, row.WeekStart.Value, row.Kind.Value, row.Target, row.CharacterId?.Value, row.RouteName)).ToArray();
        return rows is { Length: > 0 } ? JsonSerializer.SerializeToElement(rows, context.Json) : null;
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) =>
        value.ValueKind == JsonValueKind.Null || Read(value, _validationJson) is not null ? null : Invalid;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<BackupChallenge>());

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        if (context.IsMerge) return new([], 0, string.Empty) { Summaries = [] };
        if (Read(value, context.Json) is not { } rows) return Refused(Invalid);
        if (context.CheckEventBudget(rows.Length) is { } refusal) return Refused(refusal);

        var events = new List<EventForEventSourceId>(rows.Length);
        foreach (var row in rows)
        {
            var character = row.CharacterId is { } owner ? context.Entered(owner) : null;
            if (row.CharacterId is not null && character is null)
                return Refused("A weekly challenge character does not belong to this backup.");
            events.Add(new(context.Workspace, new WeeklyChallengeAccepted(context.Workspace, new(row.ChallengeId), new(row.WeekStart),
                new(row.Kind), row.Target, character, row.RouteName)));
        }
        return new(events, 0, string.Empty) { Summaries = events.Count == 0 ? [] : [new(Name, events.Count, 0)] };
    }

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    BackupChallenge[]? Read(JsonElement value, JsonSerializerOptions json)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() > MaximumEntries) return null;
        try
        {
            var rows = value.Deserialize<BackupChallenge[]>(json);
            return rows is not null && rows.All(Valid) && rows.DistinctBy(row => row.ChallengeId).Count() == rows.Length &&
                rows.GroupBy(row => row.WeekStart).All(ValidWeek) ? rows : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    static bool Valid(BackupChallenge? row) => row is not null && row.ChallengeId != Guid.Empty &&
        ChallengeWeek.TryParse(new(row.WeekStart), out _) &&
        ChallengeKind.Valid(new(row.Kind), row.Target, row.CharacterId is { } owner ? new(owner) : null, row.RouteName);

    static bool ValidWeek(IEnumerable<BackupChallenge> week) => week.Count() <= AcceptWeeklyChallenge.MaximumPerWeek &&
        week.DistinctBy(row => row.Kind).Count() == week.Count();

    static BackupSectionPlan Refused(string reason) => new([], 0, string.Empty) { Refusal = reason };

    sealed record BackupChallenge(Guid ChallengeId, string WeekStart, string Kind, long Target, Guid? CharacterId, string? RouteName);
}
