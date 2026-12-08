using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Gold.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Goals.Gold.Backup;

/// <summary>
/// The open gold goals of a workspace backup (ADR 0136). Shadowed until the central step is released, together with the
/// account goals and place notes (legacy <c>WorkspaceImportPlan.AddGoldGoals</c> and <c>WorkspaceMerge.CompareGoals</c>).
/// </summary>
[Scoped]
public sealed class GoldGoalsSection(IReadModels models) : IWorkspaceBackupSection
{
    /// <summary>The published value of a goal that was left out for want of a character; the account goals section leaves out what measures it.</summary>
    public const string Skipped = "skipped";

    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "goldGoals";

    public int MaximumEntries => GoldGoalBook.MaximumGoals;

    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore step 110, compare step 140; no admission, shape or typed check in the legacy table.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules => [new(["goldGoals"], GoldGoalBook.MaximumGoals, WorkspaceBackupLegacy.CapOrder("goldGoals"))];

    // Entries keyed by name (rows carry no character); the cap is the book's own.
    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, GoldGoalBook.MaximumGoals) { Placement = BackupRowPlacement.Keyed }];

    // Only the goals that are open now, as the player set them; progress is derived again from observations.
    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var book = await models.GetInstanceById<GoldGoalBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        var goals = (book?.Goals ?? []).OrderBy(goal => goal.SetAt).ThenBy(goal => goal.Id.Value).Select(GoldGoalExport.From).ToArray();
        return goals.Length == 0 ? null : JsonSerializer.SerializeToElement(goals, context.Json);
    }

    // Binds as the legacy deserialization of the file did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<GoldGoalExport[]>(json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The merge compares against the protected read of the book, as the legacy overlay did (an absent book is an empty array).
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(JsonSerializer.SerializeToElement((reads.Get<GoldGoalBook>()?.Goals ?? []).OrderBy(goal => goal.SetAt).ThenBy(goal => goal.Id.Value)
            .Select(GoldGoalExport.From).ToArray(), json));

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<GoldGoalExport[]>(side.Json) ?? []).Select(goal => new BackupEntry(
            null, Normalised(goal.Name),
            Text(goal.Name.Trim(), goal.TargetCopper, side.Who(goal.CharacterId), Instant(goal.Deadline), goal.PaceWindowDays, goal.DailyMinutes),
            JsonSerializer.SerializeToElement(goal, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var workspace = context.Workspace;
        const string code = WorkspaceImportWarnings.GoalCharacterNotFound;
        static BackupSectionPlan Refused(string text) => new([], 0, code) { Refusal = text };

        var goals = value.Deserialize<GoldGoalExport[]>(context.Json) ?? [];
        if (goals.Length > GoldGoalBook.MaximumGoals) return Refused($"The gold goals section {Invalid}");

        // A goal the existing workspace already holds keeps its id there, so links from new goals reach it (ADR 0161).
        var held = new Dictionary<Guid, GoldGoalId>();
        foreach (var match in context.Merge?.Matches(Name) ?? [])
            if (match.Live is not null && match.Incoming.Value.Deserialize<GoldGoalExport>(context.Json) is { } incoming &&
                match.Live.Value.Deserialize<GoldGoalExport>(context.Json) is { } live)
                held[incoming.Id] = new(live.Id);

        GoldGoalId GoldGoalFor(Guid oldId) => held.TryGetValue(oldId, out var live)
            ? live : new(ObservationIdentifier.For("imported-gold-goal", workspace, context.Old(oldId)));

        var events = new List<EventForEventSourceId>();
        var skippedIds = new Dictionary<string, string>(StringComparer.Ordinal);
        var skipped = 0;
        var validator = new SetGoldGoalValidator();
        var seen = new HashSet<Guid>();
        foreach (var goal in goals)
        {
            if (goal is not { Name: not null } || goal.Id == Guid.Empty || goal.CharacterId == Guid.Empty || !seen.Add(goal.Id))
                return Refused($"A gold goal {Invalid}");
            var owner = goal.CharacterId is { } character ? context.RawCharacter(character) : null;
            // An unmapped character is checked as some character, so a bad entry is refused, not half read.
            var set = new SetGoldGoal(workspace, GoldGoalFor(goal.Id), goal.Name, goal.TargetCopper,
                owner ?? (goal.CharacterId is null ? null : CharacterId.New()), goal.Deadline,
                new(goal.PaceWindowDays), goal.DailyMinutes is { } minutes ? new(minutes) : null);
            if (!validator.Validate(set).IsValid || !set.Decide(new GoldGoalBook(workspace, [], false)).TryGetResult(out var recorded))
                return Refused($"The gold goal \"{Shown(goal.Name)}\" {Invalid}");
            if (goal.CharacterId is not null && owner is null)
            {
                skipped++;
                skippedIds[goal.Id.ToString("N")] = Skipped;
                continue;
            }

            events.Add(new(workspace, recorded) { Occurred = goal.SetAt });
        }

        // The legacy step added its section row only when something was restored or skipped; the default row is events and skips.
        return new(events, skipped, code) { Published = skippedIds, Summaries = events.Count + skipped > 0 ? null : [] };
    }

    // Refusals quote the file; keep the quote short and on one line.
    static string Shown(string? text) =>
        string.Concat((text ?? string.Empty).Where(character => !char.IsControl(character)).Take(60));

    // Names are the same when they read the same: case and spacing do not make a second entry.
    static string Normalised(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    static long? Instant(DateTimeOffset? at) => at?.ToUnixTimeMilliseconds();

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);
}
