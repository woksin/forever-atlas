using System.Text.Json;
using System.Text.Json.Serialization;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Market.Opportunities.Plans.Linking;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Market.Opportunities.Plans.Backup;

/// <summary>Links from opportunity plans to ledger cash. Shadowed until released together with opportunityPlans, gdkpCash and farmSessions.
/// The comparison stays central; this section loads the central <c>OpportunityLinkTargets</c> and restores from them and from the cash maps
/// the gdkpCash and farmSessions sections publish.</summary>
[Scoped]
public sealed class OpportunityLedgerLinksSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";
    const string Unavailable = "opportunityLedgerLinkUnavailable";

    // BackupDestination carries no serializer options: strings and numbers are both read for the cash direction.
    static readonly JsonSerializerOptions Read = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public string Name => "opportunityLedgerLinks";

    // Legacy WorkspaceImportLimits.MaxEvents.
    public int MaximumEntries => WorkspaceImportLimits.MaxEvents;

    public IReadOnlyList<string> DependsOn => ["opportunityPlans", "gdkpCash", "farmSessions"];

    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules => [new([Name], MaximumEntries, WorkspaceBackupLegacy.CapOrder(Name))];

    // The central comparison keeps the alias checks and the GDKP alias fingerprint (WorkspaceBackupLegacy.CentralComparisons).
    public IReadOnlyList<BackupMergeGroup> MergeGroups => [];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var plans = (await OpportunityPlans.Read(context.Workspace, models).WaitAsync(cancellationToken)).ToArray();
        if (!plans.Any(plan => plan.LedgerEntryIds.Length > 0)) return null;
        var links = OpportunityLedgerLinkExport.From(plans, await LedgerStatement.ReadLines(context.Workspace, models, cancellationToken));
        if (links.Length == 0) return null;
        // Farm keys are exported as the portable session id, as the central export does.
        if (links.Any(link => link.LedgerEntryId.StartsWith("farm:", StringComparison.Ordinal)))
        {
            var index = await models.GetInstanceById<FarmSessionBackupIndex>(context.Workspace.Value).WaitAsync(cancellationToken);
            var portable = (index?.Entries ?? []).ToDictionary(entry => entry.StreamId, entry => entry.SessionId);
            links = [.. links.Select(link => link with { LedgerEntryId = OpportunityLedgerLinkExport.FarmKey(link.LedgerEntryId, portable) })];
        }

        return JsonSerializer.SerializeToElement(links, context.Json);
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // Legacy deserialized the whole array before any typed check.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<OpportunityLedgerLinkExport?[]>(json);

    // The central targets, one instance for compare and restore (A1): a port of WorkspaceMerge.ReadOpportunityLinkTargets.
    public async Task<object?> LoadDestination(BackupDestination destination, CancellationToken cancellationToken)
    {
        var lines = await LedgerStatement.ReadLines(destination.Workspace, models, cancellationToken);
        var plans = await OpportunityPlans.Read(destination.Workspace, models).WaitAsync(cancellationToken);
        var farmSessions = destination.Guarded.Get<FarmSessionBackupIndex>();
        var portable = (farmSessions?.Entries ?? []).ToDictionary(entry => entry.StreamId, entry => entry.SessionId);
        var eligible = lines.Where(OpportunityLedgerCash.CanAttribute).ToArray();
        var cash = eligible.Select(line => line.Key).ToHashSet(StringComparer.Ordinal);
        var claims = plans.SelectMany(plan => plan.LedgerEntryIds.Select(key => (Key: key, plan.CandidateKey)))
            .DistinctBy(claim => claim.Key).ToDictionary(claim => claim.Key, claim => claim.CandidateKey, StringComparer.Ordinal);
        var targets = new OpportunityLinkTargets(cash, claims, new(StringComparer.Ordinal));
        if (Held<FarmSessionExport>(destination, "farmSessions") is { Length: > 0 } sessions) targets.MatchFarmCash(sessions, eligible, portable);
        foreach (var row in Held<GdkpCashExport>(destination, "gdkpCash") ?? [])
        {
            var source = CashFlowKeys.Gdkp(row.Id);
            var target = CashFlowKeys.Gdkp(WorkspaceImportPlan.ImportedGdkpId(destination.Workspace, destination.Fingerprint, row.Id));
            if (cash.Contains(target) && !cash.Contains(source)) targets.Aliases.TryAdd(source, target);
        }

        return targets;
    }

    // The links are compared centrally (MergeGroups is empty), so the section offers no rows of its own.
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => [];

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(entry => entry.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var links = value.Deserialize<OpportunityLedgerLinkExport?[]>(context.Json) ?? throw new JsonException();
        // Legacy ran only for a non-empty array: no row and no warning otherwise.
        if (links.Length == 0) return new([], 0, Unavailable) { Summaries = [] };
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (links.Length > MaximumEntries || !links.All(link => link is not null && PlanInputs.IsCandidateKey(link.CandidateKey) &&
            OpportunityLedgerCash.IsKey(link.LedgerEntryId) && seen.Add(link.LedgerEntryId)))
            return new([], 0, Unavailable) { Refusal = $"The opportunity ledger links section {Invalid}" };

        var targets = context.Preload as OpportunityLinkTargets ?? OpportunityLinkTargets.Empty;
        // Live candidates (merge) plus the candidates of the file's own plans, as legacy seed.OpportunityCandidates + export plans.
        var candidates = new HashSet<string>(targets.Claimed.Values, StringComparer.Ordinal);
        if (context.Merge?.Live("opportunityPlans") is { ValueKind: JsonValueKind.Array } live)
            foreach (var plan in live.EnumerateArray())
                if (plan.ValueKind == JsonValueKind.Object && plan.TryGetProperty("candidateKey", out var key) && key.GetString() is { } text) candidates.Add(text);
        candidates.UnionWith(context.Published("opportunityPlans").Keys);
        var gdkp = context.Published("gdkpCash");
        var farm = context.Published("farmSessions");
        var claimed = targets.Claimed.Keys.ToHashSet(StringComparer.Ordinal);
        var events = new List<EventForEventSourceId>();
        var restored = 0;
        foreach (var link in links.OfType<OpportunityLedgerLinkExport>())
        {
            if (!candidates.Contains(link.CandidateKey) || Resolve(targets, gdkp, farm, link.LedgerEntryId) is not { } id || !claimed.Add(id)) continue;
            events.Add(new(OpportunityPlanId.For(context.Workspace, link.CandidateKey), new OpportunityPlanLedgerLinked(id)));
            restored++;
            if (context.CheckEventBudget(events.Count) is { } tooMany) return new([], 0, Unavailable) { Refusal = tooMany };
        }

        var unavailable = links.Length - restored;
        return new(events, 0, Unavailable)
        {
            Summaries = [new(Name, restored, unavailable)],
            Warnings = new Dictionary<string, int> { [Unavailable] = unavailable }
        };
    }

    // Legacy ResolveCash: the cash restored by this file first, then what the destination already holds (alias, then a non-farm key).
    // Only GDKP rows this restore emits cash for are published; an already-indexed row resolves through the destination aliases.
    static string? Resolve(OpportunityLinkTargets targets, IReadOnlyDictionary<string, string> gdkp, IReadOnlyDictionary<string, string> farm, string id)
    {
        if (farm.TryGetValue(id, out var restoredFarm)) return restoredFarm;
        if (gdkp.TryGetValue(id, out var restoredGdkp)) return restoredGdkp;
        return targets.ExistingCash(id);
    }

    static T[]? Held<T>(BackupDestination destination, string name)
    {
        try
        {
            return destination.File(name) is { ValueKind: JsonValueKind.Array } value ? value.Deserialize<T[]>(Read) : null;
        }
        catch (JsonException)
        {
            // The section that owns the name refuses the unreadable file; there is nothing to match against.
            return null;
        }
    }
}
