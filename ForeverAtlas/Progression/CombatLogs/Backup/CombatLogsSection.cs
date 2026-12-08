using System.Text.Json;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Progression.CombatLogs.Importing;
using ForeverAtlas.Progression.CombatLogs.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Progression.CombatLogs.Backup;

/// <summary>
/// The own-character combat log receipts (ADR 0217). Shadowed until the central step is released (legacy
/// <c>WorkspaceImportCombatLogs.AddCombatLogs</c>, <c>WorkspaceMerge.CompareCombatLogs</c> and the <c>Exporting</c> combat log capture).
/// </summary>
[Scoped]
public sealed class CombatLogsSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => WorkspaceImportSections.CombatLogs;

    public int MaximumEntries => CombatLogCapture.MaximumFiles;

    // The legacy step resolved characters through the identity rows alone.
    public IReadOnlyList<string> DependsOn => ["accountExports", "characterIdentities", "characterIdentityDecisions"];

    // Restore 440, compare 470; no admission, shape or typed check.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The six legacy cap rows, each at its legacy place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name], CombatLogCapture.MaximumFiles, WorkspaceBackupLegacy.CapOrder("combatLogs")),
        new([Name, "*", "deaths"], CombatLogCapture.MaximumFacts, WorkspaceBackupLegacy.CapOrder("combatLogs", "*", "deaths")),
        new([Name, "*", "raids"], CombatLogCapture.MaximumRaids, WorkspaceBackupLegacy.CapOrder("combatLogs", "*", "raids")),
        new([Name, "*", "raids", "*", "characterIds"], CombatLogCapture.MaximumCharacters, WorkspaceBackupLegacy.CapOrder("combatLogs", "*", "raids", "*", "characterIds")),
        new([Name, "*", "raids", "*", "uses"], CombatLogCapture.MaximumFacts, WorkspaceBackupLegacy.CapOrder("combatLogs", "*", "raids", "*", "uses")),
        new([Name, "*", "raids", "*", "attempts"], CombatLogCapture.MaximumFacts, WorkspaceBackupLegacy.CapOrder("combatLogs", "*", "raids", "*", "attempts"))
    ];

    public IReadOnlyList<BackupMergeGroup> MergeGroups =>
        [new(Name, BackupMergeGroupKind.Entries, CombatLogCapture.MaximumFiles) { Placement = BackupRowPlacement.Keyed }];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var logs = (await models.Current<CombatLogFile>(file => file.WorkspaceId == context.Workspace).WaitAsync(cancellationToken))
            .Select(file => file.Capture).OrderBy(capture => capture.Hash, StringComparer.Ordinal).ToArray();
        return logs.Length == 0 ? null : JsonSerializer.SerializeToElement(logs, context.Json);
    }

    // Binds as the legacy deserialization did; a failure refuses the file as unreadable.
    public void Bind(JsonElement value, JsonSerializerOptions json) => Read(value, json);

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // The receipts the workspace has indexed, including those not yet projected; the legacy seed of a merge.
    // Read from the merge command's guarded snapshot, the one the append is protected by.
    public Task<object?> LoadDestination(BackupDestination destination, CancellationToken cancellationToken) =>
        Task.FromResult<object?>(destination.Merging
            ? destination.Guarded.Get<WorkspaceContents>()?.CombatLogIds?.Select(id => id.Value).ToArray() ?? []
            : Array.Empty<Guid>());

    // An index entry holds the hash even if the receipt is not yet projected: a receipt of the file it names is already held.
    public void Matched(string group, BackupMatchRows rows)
    {
        var indexed = (rows.Destination as Guid[] ?? []).ToHashSet();
        // Every indexed receipt the destination preview does not show still holds a place of the cap, whether or not the file names it.
        var liveIds = rows.Live.Select(row => CombatLogId.For(rows.Workspace, row.Key).Value).ToHashSet();
        rows.HeldUnits += indexed.Count(id => !liveIds.Contains(id));
        for (var index = 0; index < rows.Rows.Count; index++)
            if (rows.Rows[index].State == BackupMatchState.New && indexed.Contains(CombatLogId.For(rows.Workspace, rows.Rows[index].Incoming.Key).Value))
                rows.Mark(index, BackupMatchState.Identical);
    }

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) =>
        [.. (Read(value, side.Json) ?? []).Where(log => log is not null)
            .Select(log => new BackupEntry(null, log.Hash, log.Hash, JsonSerializer.SerializeToElement(log, side.Json)))];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(row => row.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

        if (Read(value, context.Json) is not { Length: > 0 } logs) return new([], 0, string.Empty) { Summaries = [] };
        if (logs.Length > CombatLogCapture.MaximumFiles) return Refused($"The combat logs section {Invalid}");

        HashSet<Guid> indexed = [.. context.Preload as Guid[] ?? []];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var events = new List<EventForEventSourceId>();
        int restored = 0, unavailable = 0;
        foreach (var log in logs)
        {
            if (log is null || !log.IsValid() || !seen.Add(log.Hash)) return Refused($"A combat log entry {Invalid}");
            var id = CombatLogId.For(context.Workspace, log.Hash).Value;
            if (indexed.Contains(id)) continue;
            var capture = RestoreCombatLog(log, context, out var missing);
            if (missing) unavailable++;
            if (!capture.HasObservations) continue;
            if (indexed.Count >= CombatLogCapture.MaximumFiles) return Refused($"The combat logs section {Invalid}");
            indexed.Add(id);
            events.AddRange(CombatLogImported.Events(context.Workspace, capture));
            restored++;
        }

        // The legacy row counts receipts, not events, and its warning counts the receipts that lost a character.
        return new(events, 0, string.Empty)
        {
            Summaries = [new(Name, restored, logs.Length - restored)],
            Warnings = unavailable > 0 ? new Dictionary<string, int> { [WorkspaceImportWarnings.CombatLogCharacterUnavailable] = unavailable } : new Dictionary<string, int>()
        };
    }

    static CombatLogCapture RestoreCombatLog(CombatLogCapture log, BackupRestoreContext context, out bool unavailable)
    {
        CharacterId? Owner(Guid oldId) =>
            context.Entered(oldId) is { } owner && !context.IsRetiredHere(owner) && !context.IsLinkedAway(oldId) ? owner : null;

        var partial = log.Partial;
        var owners = log.Raids.SelectMany(raid => raid.CharacterIds).Concat(log.Deaths.Select(death => death.CharacterId)).Distinct()
            .ToDictionary(character => character, character => Owner(character.Value));
        unavailable = owners.Values.Any(owner => owner is null);
        if (unavailable) partial = true;
        var raids = log.Raids.Select(raid => raid with
        {
            CharacterIds = [.. raid.CharacterIds.Select(id => owners[id]).OfType<CharacterId>().Distinct()],
            Uses = [.. raid.Uses.Where(use => owners[use.CharacterId] is not null)
                .Select(use => use with { CharacterId = owners[use.CharacterId]! })]
        }).Where(raid => raid.CharacterIds.Length > 0).ToArray();
        var deaths = log.Deaths.Where(death => owners[death.CharacterId] is not null)
            .Select(death => death with { CharacterId = owners[death.CharacterId]! }).ToArray();
        return CombatLogCapture.From(log.Hash, partial, raids, deaths);
    }

    // The file's reader binds names without regard to case.
    static CombatLogCapture[]? Read(JsonElement value, JsonSerializerOptions json) =>
        value.Deserialize<CombatLogCapture[]>(new JsonSerializerOptions(json) { PropertyNameCaseInsensitive = true });
}
