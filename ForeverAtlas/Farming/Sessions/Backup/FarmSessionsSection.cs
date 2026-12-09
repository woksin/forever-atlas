using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Farming.Sessions.Backup;

/// <summary>What the farm sessions and the journal notes of one capture run both derive from, read once per run.</summary>
/// <param name="Sessions">The owned, non-sample sessions of the workspace.</param>
/// <param name="Index">The portable session ids of restored sessions.</param>
/// <param name="Backup">The sessions as exported, or the limit they are over.</param>
internal sealed record FarmSessionCaptureRead(FarmSession[] Sessions, FarmSessionBackupIndex? Index, FarmSessionBackupRead Backup)
{
    internal const string Key = "farmSessions.read";

    /// <summary>The run's one read. Owners are the characters that are not retired, as the legacy export read them.</summary>
    internal static Task<FarmSessionCaptureRead> Shared(BackupCaptureContext context, IReadModels models, IEventLog eventLog, IEventTypes eventTypes,
        CancellationToken cancellationToken) =>
        context.Shared(Key, token => Load(context, models, eventLog, eventTypes, token), cancellationToken);

    static async Task<FarmSessionCaptureRead> Load(BackupCaptureContext context, IReadModels models, IEventLog eventLog, IEventTypes eventTypes,
        CancellationToken cancellationToken)
    {
        var id = context.Workspace;
        var owners = context.Characters.Where(character => !character.IsRetired).Select(character => new CharacterId(character.Id)).ToHashSet();
        var sessions = (await models.Current<FarmSession>(session => session.WorkspaceId == id && !session.IsSample && session.CharacterId != null)
                .WaitAsync(cancellationToken)).DistinctBy(session => session.Id).OrderBy(session => session.Id.Value)
            .Where(session => owners.Contains(session.CharacterId!)).ToArray();
        var index = sessions.Length == 0 ? null : await models.GetInstanceById<FarmSessionBackupIndex>(id.Value).WaitAsync(cancellationToken);
        var backup = sessions.Length == 0 ? new FarmSessionBackupRead(null, null)
            : await new FarmSessionBackupReader(eventLog, eventTypes).ReadAsync(sessions, index, cancellationToken);
        return new(sessions, index, backup);
    }
}

/// <summary>
/// Own-character farm sessions with their recorded facts. Shadowed until the central step is released (legacy
/// <c>WorkspaceImportPlan.Builder.AddFarmSessions</c>). The merge comparison stays central (<see cref="WorkspaceBackupLegacy.CentralComparisons"/>).
/// Part of the release group farmRoutes, farmSessions, journalNotes.
/// </summary>
[Scoped]
public sealed class FarmSessionsSection(IReadModels models, IEventLog eventLog, IEventTypes eventTypes) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    /// <summary>Prefix of the published journal entries; the farm cash entries keep the <c>farm:</c> keys of <see cref="CashFlowKeys"/>.</summary>
    internal const string JournalSessionPrefix = "journal:";

    public string Name => WorkspaceImportSections.FarmSessions;

    public int MaximumEntries => WorkspaceImportLimits.MaxFarmSessions;

    // The route versions the sessions link to, and the characters the sessions name.
    public IReadOnlyList<string> DependsOn => ["farmRoutes", "characterIdentities", "characterIdentityDecisions"];

    // Restore step 480, compare step 520 (central), no admission, shape or typed check: a malformed value is the unreadable-file refusal of Bind.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    // The four legacy cap rows, each at its legacy place in the cap order.
    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name], WorkspaceImportLimits.MaxFarmSessions, WorkspaceBackupLegacy.CapOrder("farmSessions")),
        new([Name, "*", "facts"], WorkspaceImportLimits.MaxFarmSessionFacts, WorkspaceBackupLegacy.CapOrder("farmSessions", "*", "facts")),
        new([Name, "*", "facts", "*", "data", "valuation", "prices"], WorkspaceImportLimits.MaxFarmSessionFacts,
            WorkspaceBackupLegacy.CapOrder("farmSessions", "*", "facts", "*", "data", "valuation", "prices")),
        new([Name, "*", "facts", "*", "data", "movement", "rows"], 6,
            WorkspaceBackupLegacy.CapOrder("farmSessions", "*", "facts", "*", "data", "movement", "rows"))
    ];

    // The comparison reads and writes the section's JSON centrally.
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<FarmSessionExport[]>(json);

    // The merge comparison needs the same keys the restore reads, so the central step shares this instance.
    public Task<object?> LoadDestination(BackupDestination destination, CancellationToken cancellationToken) =>
        ReadKeys(destination.Workspace, destination.Guarded.Get<FarmSessionBackupIndex>(), cancellationToken);

    // The index is the merge command's guarded snapshot, the one the append is protected by.
    async Task<object?> ReadKeys(WorkspaceId workspace, FarmSessionBackupIndex? guarded, CancellationToken cancellationToken) =>
        await FarmSessionBackupKeys.ReadAsync(workspace, models, guarded, cancellationToken);

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var read = await FarmSessionCaptureRead.Shared(context, models, eventLog, eventTypes, cancellationToken);
        if (read.Backup.Sessions is not { } exports) return null;
        var routes = (await models.GetInstanceById<AuthoredFarmRouteBook>(context.Workspace.Value).WaitAsync(cancellationToken))?.Routes ?? [];
        var versions = routes.SelectMany(route => route.Versions).Select(version => version.Id).ToHashSet();
        // A link to a version the workspace no longer holds is left out (legacy Exporting.cs:438).
        var linked = exports.Select(session => session.AuthoredRouteVersionId is { } version && !versions.Contains(version)
            ? session with { AuthoredRouteVersionId = null } : session).ToArray();
        return JsonSerializer.SerializeToElement(linked, context.Json);
    }

    // Payload-free: the limit is read from the run's memo, which Capture has already completed. More sessions than accepted, a session with too
    // many facts, or too many events in all.
    public IEnumerable<ExportOverLimit> OverLimits(JsonElement? captured, BackupCaptureContext context) =>
        FarmSessionCaptureRead.Shared(context, models, eventLog, eventTypes, CancellationToken.None).GetAwaiter().GetResult().Backup.OverLimit is { } limit
            ? [limit] : [];

    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(Array.Empty<FarmSessionExport>());

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        BackupSectionPlan Refused(string text) => new([], 0, string.Empty) { Refusal = text };

        var sessions = value.Deserialize<FarmSessionExport[]>(new JsonSerializerOptions(context.Json) { PropertyNameCaseInsensitive = true }) ?? [];
        if (sessions.Length == 0) return new([], 0, string.Empty) { Summaries = [] };
        if (sessions.Length > WorkspaceImportLimits.MaxFarmSessions) return Refused($"The farm sessions section {Invalid}");

        var held = context.Preload as FarmSessionBackupKeys ?? FarmSessionBackupKeys.Empty;
        var links = context.Published("farmRoutes");
        var workspace = context.Workspace;
        var events = new List<EventForEventSourceId>();
        var published = new Dictionary<string, string>(StringComparer.Ordinal);
        var seen = new HashSet<Guid>();
        var seenStreams = held.StreamIds.ToHashSet();
        var restored = 0;
        var unavailableOwners = 0;
        var unavailableRoutes = 0;
        foreach (var session in sessions)
        {
            if (session is null || !session.IsValid() || !seen.Add(session.Id)) return Refused($"A farm session entry {Invalid}");
            if (held.PortableIds.Contains(session.Id)) continue;
            var owner = context.Entered(session.CharacterId);
            if (owner is not { } active || !context.IsActiveOwner(active) || context.IsLinkedAway(session.CharacterId))
            {
                unavailableOwners++;
                continue;
            }
            var stream = FarmSessionBackupKeys.StreamFor(workspace, session, owner);
            if (!seenStreams.Add(stream.Value)) continue;
            if (held.OwnedCount + restored >= WorkspaceImportLimits.MaxFarmSessions) return Refused($"The farm sessions section {Invalid}");
            var added = new List<EventForEventSourceId>
            {
                new(stream, new FarmSessionStarted(workspace, owner, session.RouteId is { } route ? new FarmRouteId(route) : null,
                    session.Source, session.SourceSessionKey)) { Occurred = session.StartedAt }
            };
            added.AddRange(session.Facts.Select(fact => new EventForEventSourceId(stream, fact.Data) { Occurred = fact.At }));
            if (session.AuthoredRouteVersionId is { } versionId)
            {
                if (links.ContainsKey(versionId.ToString("D"))) added.Add(new(stream, new FarmSessionRouteVersionLinked(versionId)));
                else unavailableRoutes++;
            }
            added.Add(new(workspace, new WorkspaceFarmSessionIndexed(new(session.Id, stream.Value))));
            events.AddRange(added);
            published[$"{JournalSessionPrefix}{session.Id:N}"] = $"{session.CharacterId:D}|{stream.Value:D}";
            foreach (var (index, cash) in FarmCashFacts.Read(session).Index())
                if (cash.CostCategory != FarmCostCategory.Deposits)
                    published[CashFlowKeys.Farm(session.Id, index)] = CashFlowKeys.Farm(stream.Value, index);
            if (context.CheckEventBudget(events.Count) is { } tooMany) return Refused(tooMany);
            restored++;
        }

        var warnings = new Dictionary<string, int>();
        if (unavailableOwners > 0) warnings[WorkspaceImportWarnings.FarmSessionCharacterUnavailable] = unavailableOwners;
        if (unavailableRoutes > 0) warnings[WorkspaceImportWarnings.FarmSessionRouteUnavailable] = unavailableRoutes;
        return new(events, 0, string.Empty)
        {
            Warnings = warnings,
            Published = published,
            Summaries = [new(Name, restored, sessions.Length - restored)]
        };
    }
}
