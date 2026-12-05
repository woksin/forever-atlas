// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.RecordingCost;
using ForeverAtlas.Farming.Sessions.RecordingGold;
using ForeverAtlas.Farming.Sessions.RecordingSale;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Opportunities.Plans.Linking;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

internal sealed record OpportunityLinkTargets(HashSet<string> Cash, Dictionary<string, string> Claimed, Dictionary<string, string> Aliases)
{
    internal static OpportunityLinkTargets Empty => new(new(StringComparer.Ordinal), new(StringComparer.Ordinal), new(StringComparer.Ordinal));
}

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        readonly Dictionary<string, string> _restoredOpportunityCash = new(StringComparer.Ordinal);

        string? AddOpportunityLedgerLinks()
        {
            if (export.OpportunityLedgerLinks is not { Length: > 0 } links) return null;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (links.Length > WorkspaceImportLimits.MaxEvents || !links.All(link => link is not null &&
                PlanInputs.IsCandidateKey(link.CandidateKey) && OpportunityLedgerCash.IsKey(link.LedgerEntryId) && seen.Add(link.LedgerEntryId)))
                return $"The opportunity ledger links section {Invalid}";

            var candidates = (seed?.OpportunityCandidates ?? []).Concat((export.OpportunityPlans ?? []).Select(plan => plan.CandidateKey))
                .ToHashSet(StringComparer.Ordinal);
            var targets = seed?.OpportunityLinks ?? OpportunityLinkTargets.Empty;
            var claimed = targets.Claimed.Keys.ToHashSet(StringComparer.Ordinal);
            var restored = 0;
            foreach (var link in links)
            {
                if (!candidates.Contains(link.CandidateKey) || ResolveCash(targets, link.LedgerEntryId) is not { } id || !claimed.Add(id))
                {
                    Warn(WorkspaceImportWarnings.OpportunityLedgerLinkUnavailable);
                    continue;
                }
                Events.Add(new(OpportunityPlanId.For(workspace, link.CandidateKey), new OpportunityPlanLedgerLinked(id)));
                restored++;
                if (TooManyEvents() is { } tooMany) return tooMany;
            }
            Sections.Add(new(WorkspaceImportSections.OpportunityLedgerLinks, restored, links.Length - restored));
            return null;
        }

        string? ResolveCash(OpportunityLinkTargets targets, string id) =>
            _restoredOpportunityCash.TryGetValue(id, out var restored) ? restored :
            targets.Aliases.TryGetValue(id, out var farm) ? farm : targets.Cash.Contains(id) ? id : null;

        void IndexRestoredFarmCash(FarmSessionExport session, FarmSessionId stream)
        {
            if (export.OpportunityLedgerLinks is not { Length: > 0 }) return;
            var cashFacts = session.Facts.Where(fact => fact.Data is FarmLootSold or FarmRawGoldRecorded or FarmCostRecorded);
            foreach (var (fact, index) in cashFacts.Index())
            {
                if (fact.Data is FarmCostRecorded { Category: FarmCostCategory.Deposits }) continue;
                _restoredOpportunityCash[CashFlowKeys.Farm(session.Id, index)] = CashFlowKeys.Farm(stream.Value, index);
            }
        }
    }
}
