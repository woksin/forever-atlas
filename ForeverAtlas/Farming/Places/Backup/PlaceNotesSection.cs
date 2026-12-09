using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Farming.Places.Backup;

/// <summary>
/// The player-entered place notes of a workspace backup (ADR 0209). Shadowed until the central step is released, together with the
/// gold goals and account goals (legacy <c>WorkspaceImportPlan.AddPlaceNotes</c> and <c>WorkspaceMerge.ComparePlaceNotes</c>).
/// A note attached to a goal reads the goal state the account goals section restored, through its published map: the key is the file's
/// goal id as "N" digits, and a goal is present in the map exactly when it was restored.
/// </summary>
[Scoped]
public sealed class PlaceNotesSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string AccountGoals = "accountGoals";
    const char Separator = '\u001f';

    public string Name => "placeNotes";

    public int MaximumEntries => PlaceNoteBook.MaximumNotes;

    public IReadOnlyList<string> DependsOn => [AccountGoals];

    // Restore step 420, compare step 580; no admission, shape or typed check in the legacy table.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
        [new([Name], PlaceNoteBook.MaximumNotes, WorkspaceBackupLegacy.CapOrder(Name))];

    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, PlaceNoteBook.MaximumNotes) { Placement = BackupRowPlacement.Keyed }];

    // A goal that is not exported has no place for a note to point at, so the attachment is dropped, as the legacy export did.
    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var tree = await models.GetInstanceById<GoalTree>(context.Workspace.Value).WaitAsync(cancellationToken);
        var book = await models.GetInstanceById<PlaceNoteBook>(context.Workspace.Value).WaitAsync(cancellationToken);
        return PlaceNoteExport.From(book, (tree?.Goals ?? []).Select(goal => goal.Id.Value)) is { } notes
            ? JsonSerializer.SerializeToElement(notes, context.Json)
            : null;
    }

    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<PlaceNoteExport[]>(json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The merge compares against the protected reads, as the legacy overlay did; no notes removes the section.
    public BackupGuarded? Guarded(BackupGuardedReads reads, JsonSerializerOptions json) =>
        new(PlaceNoteExport.From(reads.Get<PlaceNoteBook>(), (reads.Get<GoalTree>()?.Goals ?? []).Select(goal => goal.Id.Value)) is { } notes
            ? JsonSerializer.SerializeToElement(notes, json)
            : null);

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side)
    {
        var paths = new GoalPaths(side.Dependency(AccountGoals) is { ValueKind: JsonValueKind.Array } tree ? tree.Deserialize<AccountGoalExport[]>(side.Json) ?? [] : []);
        return [.. (value.Deserialize<PlaceNoteExport[]>(side.Json) ?? []).Select(note => new BackupEntry(
            null, Key(note, paths), note.Details.Note.Value.Trim(), JsonSerializer.SerializeToElement(note, side.Json)))];
    }

    // A note already imported from this file stays shadowed unless it is identical, as the legacy comparison marked it.
    public void Matched(string group, BackupMatchRows rows)
    {
        var ids = rows.Live.Select(row => row.Value.Deserialize<PlaceNoteExport>(rows.Json)!.Id).ToHashSet();
        for (var index = 0; index < rows.Rows.Count; index++)
        {
            var row = rows.Rows[index];
            var importedId = WorkspaceImportPlan.PlaceNoteFor(rows.Workspace, rows.Salt + row.Incoming.Value.Deserialize<PlaceNoteExport>(rows.Json)!.Id.ToString("N"));
            if (row.State != BackupMatchState.Identical && ids.Contains(importedId.Value)) rows.Mark(index, BackupMatchState.Shadowed);
        }
    }

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        const string code = WorkspaceImportWarnings.PlaceNoteGoalNotFound;
        static BackupSectionPlan Refused(string text) => new([], 0, code) { Refusal = text };

        var workspace = context.Workspace;
        if (value.Deserialize<PlaceNoteExport[]>(context.Json) is not { Length: > 0 } notes) return new([], 0, code) { Summaries = [] };
        if (notes.Length > PlaceNoteBook.MaximumNotes) return Refused($"The place notes section {Invalid}");

        // In a merge, a goal the workspace already holds keeps its id there; one restored by this import is in the published map.
        var held = new Dictionary<Guid, Guid>();
        foreach (var match in context.Merge?.Matches(AccountGoals) ?? [])
            if (match.Live is not null && match.Incoming.Value.Deserialize<AccountGoalExport>(context.Json) is { } incoming &&
                match.Live.Value.Deserialize<AccountGoalExport>(context.Json) is { } live)
                held[incoming.Id] = live.Id;
        var restoredGoals = context.Published(AccountGoals);
        var fileGoals = (context.Merge?.File(AccountGoals) ?? context.Dependency(AccountGoals)) is { ValueKind: JsonValueKind.Array } goalsValue
            ? (goalsValue.Deserialize<AccountGoalExport[]>(context.Json) ?? []).Select(goal => goal.Id).ToHashSet()
            : [];

        var events = new List<EventForEventSourceId>();
        var seen = new HashSet<Guid>();
        var validator = new PlaceNoteDetailsValidator();
        var warned = 0;
        foreach (var note in notes)
        {
            if (note?.Details is null || note.Id == Guid.Empty || !seen.Add(note.Id) ||
                note.SavedAt == default || !validator.Validate(note.Details).IsValid)
                return Refused($"A place note {Invalid}");

            var details = note.Details.Normalized();
            if (details.Attachment?.GoalId is { } goal)
            {
                if (!context.IsMerge && !fileGoals.Contains(goal)) return Refused("A place note names a goal that is not in the file.");
                if (!restoredGoals.ContainsKey(goal.ToString("N")) && !held.ContainsKey(goal))
                {
                    warned++;
                    continue;
                }

                var liveId = held.TryGetValue(goal, out var keptId)
                    ? keptId : ObservationIdentifier.For("imported-account-goal", workspace, context.Old(goal));
                details = details with { Attachment = new(PlaceAttachmentKind.Goal, liveId.ToString("D")) };
            }

            events.Add(new(workspace, new PlaceNoteSaved(WorkspaceImportPlan.PlaceNoteFor(workspace, context.Old(note.Id)), details)) { Occurred = note.SavedAt });
        }

        // The default summary row is the events and the skipped notes, and the skipped notes are the warning, as the legacy row and warning were.
        return new(events, warned, code);
    }

    static string? Coordinate(decimal? value) => value?.ToString("G29", System.Globalization.CultureInfo.InvariantCulture);

    static string Key(PlaceNoteExport note, GoalPaths paths)
    {
        var details = note.Details.Normalized();
        var attachment = details.Attachment;
        return Text(Normalised(details.Zone.Value), Coordinate(details.X?.Value), Coordinate(details.Y?.Value), attachment?.Kind,
            attachment?.GoalId is { } goal ? paths.Of(goal) : Normalised(attachment?.Key));
    }

    // Names are the same when they read the same: case and spacing do not make a second entry.
    static string Normalised(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    // A tree goal is named by its names from the root down, since ids differ between two workspaces.
    sealed class GoalPaths(IEnumerable<AccountGoalExport> goals)
    {
        readonly Dictionary<Guid, AccountGoalExport> _goals = goals.GroupBy(goal => goal.Id).ToDictionary(group => group.Key, group => group.First());
        readonly Dictionary<Guid, string> _paths = [];

        public string Of(Guid id)
        {
            if (_paths.TryGetValue(id, out var known)) return known;
            var names = new List<string>();
            var seen = new HashSet<Guid>();
            for (Guid? step = id; step is { } at && seen.Add(at);)
            {
                if (!_goals.TryGetValue(at, out var goal))
                {
                    names.Add("?" + at.ToString("N"));
                    break;
                }

                names.Add(Normalised(goal.Name));
                step = goal.ParentId;
            }

            names.Reverse();
            return _paths[id] = string.Join(Separator, names);
        }
    }
}
