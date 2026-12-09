// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Reactive.Linq;
using Cratis.Chronicle.Events.Constraints;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Plans.Linking;
using ForeverAtlas.Market.Opportunities.Plans.Unlinking;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Opportunities.Plans;

public record OpportunityPlanId(Guid Value) : EventSourceId<Guid>(Value)
{
    internal static OpportunityPlanId For(WorkspaceId workspace, string candidateKey) =>
        new(ObservationIdentifier.For("opportunity-plan", workspace, candidateKey));
}

public record OpportunityItemClaim(int ItemId, int Quantity, CharacterId? CharacterId = null);

public record OpportunityPlanScenario(MarketKey MarketKey, string Strategy, int? ItemNumber, string ModelVersion, DateTimeOffset EvaluatedAt);

public record OpportunityPlanEvidence(string Version, string Source, string SnapshotId, string GameBuild,
    DateTimeOffset ObservedAt, DateTimeOffset RetrievedAt, DateTimeOffset ValidUntil, string[] Sources, string[] SnapshotIds)
{
    internal static bool CanRetain(CandidateEvidence evidence) => evidence.Sources.Append(evidence.Source)
        .All(source => SourceRights.CanPersist(source, SourceCapabilities.DerivedPersistence));

    internal bool CanExport() => Sources.Append(Source)
        .All(source => SourceRights.CanExport(source, SourceCapabilities.DerivedPersistence));

    internal static OpportunityPlanEvidence From(OpportunityCandidate candidate) => new(candidate.Version, candidate.Evidence.Source,
        candidate.Evidence.SnapshotId, candidate.Evidence.GameBuild, candidate.Evidence.ObservedAt, candidate.Evidence.RetrievedAt,
        candidate.Evidence.ValidUntil, candidate.Evidence.Sources, candidate.Evidence.SnapshotIds);
}

// The stream is derived from the workspace and canonical candidate key; the append allows one adoption on that stream.
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("opportunity-plan-adopted")]
[Unique("opportunity-plan-adopted-once", "This candidate already has a plan in this workspace.")]
public record OpportunityPlanAdopted(WorkspaceId WorkspaceId, string CandidateKey, OpportunityPlanScenario Scenario,
    OpportunityPlanEvidence? Evidence, DateTimeOffset ValidUntil, OpportunityItemClaim[] ItemClaims, long GoldBudgetCopper,
    DateTimeOffset? RestoredAdoptedAt = null);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("opportunity-plan-abandoned")]
[Unique("opportunity-plan-closed-once", "This opportunity plan is already closed.")]
public record OpportunityPlanAbandoned;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("opportunity-plan-completed")]
[Unique("opportunity-plan-closed-once", "This opportunity plan is already closed.")]
public record OpportunityPlanCompleted;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("opportunity-plan-evidence-expired")]
[Unique("opportunity-plan-expired-once", "This opportunity plan's evidence already expired.")]
public record OpportunityPlanEvidenceExpired;

public enum OpportunityPlanState { Saved, Completed, Abandoned }

[ReadModel]
public record OpportunityPlans(OpportunityPlanId Id, WorkspaceId WorkspaceId, string CandidateKey, OpportunityPlanScenario Scenario,
    OpportunityPlanEvidence? Evidence, DateTimeOffset ValidUntil, OpportunityItemClaim[] ItemClaims, long GoldBudgetCopper,
    DateTimeOffset AdoptedAt, OpportunityPlanState State, bool EvidenceExpired)
{
    public string[] LedgerEntryIds { get; init; } = [];

    internal bool HasActiveAllocations(DateTimeOffset now) => State == OpportunityPlanState.Saved && !EvidenceExpired && ValidUntil > now;

    internal static async Task<IEnumerable<OpportunityPlans>> Read(WorkspaceId workspaceId, IReadModels models) =>
        await models.Current<OpportunityPlans>(plan => plan.WorkspaceId == workspaceId);

    public static ISubject<IEnumerable<OpportunityPlans>> PlansInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
            rm.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId && !workspace.IsDeleted && !workspace.IsDemo),
            rm.Observe<OpportunityPlans>(plan => plan.WorkspaceId == workspaceId),
            (workspaces, plans) => workspaces.Any() ? plans.OrderByDescending(plan => plan.AdoptedAt).AsEnumerable() : [])
            .AsLiveQuery();

    public static OpportunityPlans Reduce(OpportunityPlanAdopted adopted, OpportunityPlans? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), adopted.WorkspaceId, adopted.CandidateKey, adopted.Scenario,
            adopted.Evidence, adopted.ValidUntil, adopted.ItemClaims, adopted.GoldBudgetCopper, adopted.RestoredAdoptedAt ?? context.Occurred,
            OpportunityPlanState.Saved, false);

    public static OpportunityPlans? Reduce(OpportunityPlanAbandoned abandoned, OpportunityPlans? current) =>
        current is { State: OpportunityPlanState.Saved } ? current with { State = OpportunityPlanState.Abandoned } : current;

    public static OpportunityPlans? Reduce(OpportunityPlanCompleted completed, OpportunityPlans? current) =>
        current is { State: OpportunityPlanState.Saved } ? current with { State = OpportunityPlanState.Completed } : current;

    public static OpportunityPlans? Reduce(OpportunityPlanEvidenceExpired expired, OpportunityPlans? current) =>
        current is null ? null : current with { EvidenceExpired = true };

    public static OpportunityPlans? Reduce(OpportunityPlanLedgerLinked linked, OpportunityPlans? current) =>
        current is null || current.LedgerEntryIds.Contains(linked.LedgerEntryId, StringComparer.Ordinal) ? current
            : current with { LedgerEntryIds = [.. current.LedgerEntryIds, linked.LedgerEntryId] };

    public static OpportunityPlans? Reduce(OpportunityPlanLedgerUnlinked unlinked, OpportunityPlans? current) =>
        current is null ? null : current with { LedgerEntryIds = [.. current.LedgerEntryIds.Where(id => id != unlinked.LedgerEntryId)] };

    public static OpportunityPlans? Reduce(WorkspaceItemRemoved removed, OpportunityPlans? current) => null;
    public static OpportunityPlans? Reduce(OpportunityPlanRemovedWithWorkspace removed, OpportunityPlans? current) => null;
}
