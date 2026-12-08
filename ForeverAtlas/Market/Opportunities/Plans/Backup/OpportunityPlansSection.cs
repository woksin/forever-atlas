using System.Text.Json;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.DependencyInjection;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities.Personal;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Workspaces.Workspace.Exporting;
using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Market.Opportunities.Plans.Backup;

/// <summary>Adopted opportunity plans, restored as history and never as active claims. Shadowed until released together with
/// opportunityLedgerLinks, which reads the candidate keys this section publishes.</summary>
[Scoped]
public sealed class OpportunityPlansSection(IReadModels models) : IWorkspaceBackupSection
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    public string Name => "opportunityPlans";

    public int MaximumEntries => PlanInputs.MaxPlans;

    public IReadOnlyList<string> DependsOn => ["characterIdentities", "characterIdentityDecisions"];

    // Restore step 550, compare step 530; no admission, shape or typed check.
    public WorkspaceBackupPosition Position => WorkspaceBackupLegacy.Of(Name);

    public IReadOnlyList<BackupCapRule> CapRules =>
    [
        new([Name], PlanInputs.MaxPlans, WorkspaceBackupLegacy.CapOrder(Name)),
        new([Name, "*", "itemClaims"], PlanInputs.MaxItemClaims, WorkspaceBackupLegacy.CapOrder(Name, "*", "itemClaims"))
    ];

    public async Task<JsonElement?> Capture(BackupCaptureContext context, CancellationToken cancellationToken)
    {
        var plans = (await OpportunityPlans.Read(context.Workspace, models).WaitAsync(cancellationToken))
            .OrderBy(plan => plan.AdoptedAt).ThenBy(plan => plan.CandidateKey, StringComparer.Ordinal)
            .Select(OpportunityPlanExport.From).ToArray();
        return plans.Length == 0 ? null : JsonSerializer.SerializeToElement(plans, context.Json);
    }

    public string? Validate(JsonElement value, BackupValidationPhase phase) => null;

    // Legacy deserialized the whole array before any typed check.
    public void Bind(JsonElement value, JsonSerializerOptions json) => value.Deserialize<OpportunityPlanExport?[]>(json);

    // A candidate already adopted in the target cannot be adopted again, even if the file's state differs: same key, same content.
    public BackupEntry[] Preview(JsonElement value, BackupPreviewSide side) => value.EnumerateArray()
        .Select(item => new BackupEntry(null, item.GetProperty("candidateKey").GetString() ?? string.Empty, string.Empty, item)).ToArray();

    public JsonElement Merge(IEnumerable<BackupEntry> selected) => JsonSerializer.SerializeToElement(selected.Select(entry => entry.Value));

    public Task<ValidationResult?> CheckMergeAdmission(WorkspaceId workspace, IEnumerable<EventForEventSourceId> events, WorkspaceContents contents,
        JsonElement? previewedLive, ICommandPipeline pipeline, CancellationToken cancellationToken) => Task.FromResult<ValidationResult?>(null);

    public BackupSectionPlan Restore(JsonElement value, BackupRestoreContext context)
    {
        var entries = value.Deserialize<OpportunityPlanExport?[]>(context.Json) ?? throw new JsonException();
        // Legacy ran only for a non-empty array: no row and no warning otherwise.
        if (entries.Length == 0) return new([], 0, string.Empty) { Summaries = [] };
        var keys = new HashSet<string>(StringComparer.Ordinal);
        if (entries.Length > PlanInputs.MaxPlans || !entries.All(entry => IsValid(entry) && keys.Add(entry!.CandidateKey)))
            return Refused($"The opportunity plans section {Invalid}");

        var events = new List<EventForEventSourceId>();
        var warnings = new Dictionary<string, int>(StringComparer.Ordinal);
        var published = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in entries.OfType<OpportunityPlanExport>())
        {
            var id = OpportunityPlanId.For(context.Workspace, entry.CandidateKey);
            // Backups don't prove that market evidence or free holdings still apply, particularly after a merge.
            // Restore the intentions as history and never activate claims through the backup path.
            events.Add(new(id, new OpportunityPlanAdopted(context.Workspace, entry.CandidateKey, entry.Scenario, null,
                entry.ValidUntil ?? entry.AdoptedAt, Claims(entry, context, warnings), entry.GoldBudgetCopper, entry.AdoptedAt)));
            if (entry.EvidenceExpired || entry.State == OpportunityPlanState.Saved) events.Add(new(id, new OpportunityPlanEvidenceExpired()));
            if (entry.State == OpportunityPlanState.Abandoned) events.Add(new(id, new OpportunityPlanAbandoned()));
            if (entry.State == OpportunityPlanState.Completed) events.Add(new(id, new OpportunityPlanCompleted()));
            if (entry.State == OpportunityPlanState.Saved && !entry.EvidenceExpired) Bump(warnings, "opportunityPlanRestoredStale");
            published[entry.CandidateKey] = entry.CandidateKey;
        }

        // Legacy counted rows, not events, and checked the event budget once after the step.
        return new(events, 0, string.Empty) { Warnings = warnings, Published = published, Summaries = [new(Name, entries.Length, 0)] };
    }

    static BackupSectionPlan Refused(string refusal) => new([], 0, string.Empty) { Refusal = refusal };

    static void Bump(Dictionary<string, int> warnings, string code) => warnings[code] = warnings.GetValueOrDefault(code) + 1;

    static OpportunityItemClaim[] Claims(OpportunityPlanExport plan, BackupRestoreContext context, Dictionary<string, int> warnings)
    {
        var claims = new List<OpportunityItemClaim>(plan.ItemClaims.Length);
        foreach (var claim in plan.ItemClaims)
        {
            if (claim.CharacterId is not { } source)
            {
                claims.Add(claim);
                continue;
            }

            // Active owner: entered, and neither archived here nor a linked alias (legacy IsActiveOwner).
            if (context.Entered(source.Value) is { } owner && context.IsActiveOwner(owner) &&
                !claims.Exists(row => row.ItemId == claim.ItemId && row.CharacterId == owner))
                claims.Add(claim with { CharacterId = owner });
            else
                Bump(warnings, "opportunityClaimCharacterUnavailable");
        }

        return [.. claims];
    }

    static bool IsValid(OpportunityPlanExport? plan) =>
        plan is { Scenario: { ItemNumber: null or > 0, ModelVersion: "generic-v1" } scenario } &&
        scenario.MarketKey?.Value is { Length: <= 120 } && PlayerContext.IsCanonical(scenario.MarketKey) &&
        PlanInputs.IsCandidateKey(plan.CandidateKey, scenario.Strategy) && (scenario.ItemNumber is not { } item ||
            plan.CandidateKey.StartsWith($"{MarketItemId.For(scenario.MarketKey, item).Value:D}~", StringComparison.Ordinal)) &&
        scenario.EvaluatedAt != default && plan.AdoptedAt >= scenario.EvaluatedAt && (plan.ValidUntil is not { } until || plan.AdoptedAt < until) &&
        Enum.IsDefined(plan.State) && PlanInputs.AreClaimsValid(plan.ItemClaims) && PlanInputs.IsBudget(plan.GoldBudgetCopper);
}
