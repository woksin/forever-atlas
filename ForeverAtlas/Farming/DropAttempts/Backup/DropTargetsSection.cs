using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.DropAttempts.Defining;
using ForeverAtlas.Farming.DropAttempts.MarkingObtained;
using ForeverAtlas.Farming.DropAttempts.RecordingAttempts;
using ForeverAtlas.Farming.DropAttempts.Tracking;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Farming.DropAttempts.Backup;

/// <summary>
/// The drop targets the player entered and the attempts and obtained mark they added by hand. Shadowed until the central
/// step is released (legacy <c>WorkspaceImportPlan.AddDropTargets</c> and <c>WorkspaceMerge.CompareEntries</c>).
/// </summary>
[Scoped]
public sealed class DropTargetsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "dropTargets";

    // Legacy WorkspaceImportLimits.MaxDropTargets.
    public int MaximumEntries => WorkspaceImportLimits.MaxDropTargets;

    // Characters are resolved through the identity rows, as the legacy step did.
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore step 20, compare step 70, no admission, no shape or typed check in the legacy table. The legacy phase-2 deserialize is the
    // Bind step of the contract, which refuses an unreadable section before any typed check runs.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The two legacy cap rows, each at its legacy place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new(["dropTargets"], WorkspaceImportLimits.MaxDropTargets, WorkspaceBackupLegacy.CapOrder("dropTargets")),
        new(["dropTargets", "*", "manualAttempts"], WorkspaceImportLimits.MaxAttemptRowsPerDropTarget,
            WorkspaceBackupLegacy.CapOrder("dropTargets", "*", "manualAttempts"))
    ];

    // The legacy export captured every target of the workspace, for every audience and every character.
    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var workspace = context.Workspace;
        var targets = (await models.Current<DropTarget>(target => target.WorkspaceId == workspace).WaitAsync(cancellationToken))
            .OrderBy(target => target.DefinedAt).ThenBy(target => target.Id.Value).Select(DropTargetExport.From).ToArray();
        return targets.Length == 0 ? null : JsonSerializer.SerializeToElement(targets, context.Json);
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<DropTargetExport[]>(json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (value.Deserialize<DropTargetExport[]>(side.Json) ?? []).Where(target => target is not null).Select(target => new BackupEntry(
            null, Normalised(target.Name), Text(target.ItemId, target.Name.Trim(), target.Basis, target.InstanceName, target.RouteId, target.Area, target.EstimatedChance,
                Instant(target.CountFrom),
                target.ManualAttempts.GroupBy(attempt => side.Who(attempt.CharacterId) ?? string.Empty).OrderBy(by => by.Key, StringComparer.Ordinal)
                    .Select(by => new object[] { by.Key, by.Sum(attempt => (long)attempt.Count) }).ToArray(),
                target.ManuallyObtainedAt is not null, side.Who(target.ManuallyObtainedBy)),
            JsonSerializer.SerializeToElement(target, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var workspace = context.Workspace;
        var events = new List<EventForEventSourceId>();
        var warnings = new Dictionary<string, int>();
        var code = WorkspaceImportWarnings.DropAttemptCharacterNotFound;
        BackupSectionPlan Refused(string text) => new([], 0, code) { Refusal = text };

        // The count and the mark are the player's own and are kept; only who they were for is lost. RawCharacter is the legacy Character().
        CharacterId? KnownOrNobody(Guid? oldId)
        {
            var mapped = oldId is { } old ? context.RawCharacter(old) : null;
            if (oldId is not null && mapped is null) warnings[code] = warnings.GetValueOrDefault(code) + 1;
            return mapped;
        }

        if (value.Deserialize<DropTargetExport[]>(context.Json) is not { } targets) return new([], 0, code);
        if (targets.Length > WorkspaceImportLimits.MaxDropTargets) return Refused($"The drop targets section {Invalid}");
        var seen = new HashSet<Guid>();
        var validator = new DefineDropTargetValidator();
        foreach (var target in targets)
        {
            if (target is not { Name: not null, ManualAttempts: not null } || target.Id == Guid.Empty || !seen.Add(target.Id))
                return Refused($"A drop target {Invalid}");
            var define = new DefineDropTarget(workspace, target.ItemId, new(target.Name), target.Basis,
                target.InstanceName is { } instance ? new(instance) : null,
                target.RouteId is null ? null : new FarmRouteId(target.RouteId), target.Area,
                target.EstimatedChance is { } chance ? new(chance) : null, target.CountFrom);
            if (!validator.Validate(define).IsValid) return Refused($"The drop target \"{Shown(target.Name)}\" {Invalid}");
            DropTargetId id = ObservationIdentifier.For("imported-drop-target", workspace, context.Old(target.Id));
            events.AddRange(define.Handle(id).Item2.Select(@event => At(@event, target.DefinedAt)));
            if (PlanManualAttempts(id, target.ManualAttempts, KnownOrNobody) is not { } attempts) return Refused($"The drop target \"{Shown(target.Name)}\" {Invalid}");
            events.AddRange(attempts);

            // The global budget counts the events of earlier sections plus this section's so far, before the obtained mark.
            if (context.CheckEventBudget(events.Count) is { } tooMany) return Refused(tooMany);

            if (target.ManuallyObtainedAt is { } obtainedAt)
                events.Add(new(id, new DropTargetMarkedObtained(KnownOrNobody(target.ManuallyObtainedBy), obtainedAt)) { Occurred = obtainedAt });
            else if (target.ManuallyObtainedBy is not null)
                return Refused($"The drop target \"{Shown(target.Name)}\" {Invalid}");
        }

        // The legacy step reported the number of targets in its section row and none for an empty array; the plan would count events.
        return new(events, 0, code)
        {
            Warnings = warnings,
            Summaries = targets.Length > 0 ? [new(Name, targets.Length, 0)] : []
        };
    }

    // Null when the rows are not ones the screen could have produced. The read model keeps one row per character and
    // UTC day, so that is what is recorded: rows are summed per character as mapped here (unidentified characters
    // count together, as nobody's) and day, and each character's running total must stay within what
    // RecordDropAttempts allows after every day. A correction can therefore not borrow from another character.
    static EventForEventSourceId[]? PlanManualAttempts(DropTargetId id, DropTargetManualAttemptsExport[] rows, Func<Guid?, CharacterId?> known)
    {
        const int most = int.MaxValue / 2;
        if (rows.Length > WorkspaceImportLimits.MaxAttemptRowsPerDropTarget ||
            rows.Any(row => row is null || row.Count == 0 || row.Count is < -most or > most))
            return null;

        // At most 5000 rows of at most 2^30 each: the sums cannot leave a long.
        var days = rows.Select(row => (Character: known(row.CharacterId), row.At, row.Count))
            .GroupBy(row => (row.Character, Day: row.At.UtcDateTime.Date))
            .Select(day => (day.Key.Character, At: day.Max(row => row.At), Count: day.Sum(row => (long)row.Count)))
            .OrderBy(day => day.At).ToArray();
        var totals = new Dictionary<Guid, long>();
        foreach (var (character, _, count) in days)
        {
            var by = character?.Value ?? Guid.Empty;
            var total = totals[by] = totals.GetValueOrDefault(by) + count;
            if (count is < -most or > most || total is < 0 or > most) return null;
        }

        return [.. days.Where(day => day.Count != 0).Select(day =>
            new EventForEventSourceId(id, new DropAttemptsRecorded(day.Character, (int)day.Count)) { Occurred = day.At })];
    }

    // Entered text keeps the time it was entered, as the read models show it.
    static EventForEventSourceId At(EventForEventSourceId @event, DateTimeOffset occurred) =>
        new(@event.EventSourceId, @event.Event) { Occurred = occurred };

    // Refusals quote the file; keep the quote short and on one line.
    static string Shown(string? text) =>
        string.Concat((text ?? string.Empty).Where(character => !char.IsControl(character)).Take(60));

    // Names are the same when they read the same: case and spacing do not make a second entry.
    static string Normalised(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    static long? Instant(DateTimeOffset? at) => at?.ToUnixTimeMilliseconds();

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);
}
