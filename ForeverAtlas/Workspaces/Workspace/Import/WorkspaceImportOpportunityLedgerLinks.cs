// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.RecordingCost;
using ForeverAtlas.Farming.Sessions.RecordingGold;
using ForeverAtlas.Farming.Sessions.RecordingSale;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Opportunities.Plans.Linking;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

internal sealed record OpportunityLinkTargets(HashSet<string> Cash, Dictionary<string, string> Claimed, Dictionary<string, string> Aliases)
{
    internal static OpportunityLinkTargets Empty => new(new(StringComparer.Ordinal), new(StringComparer.Ordinal), new(StringComparer.Ordinal));

    internal string? ExistingCash(string id) => Aliases.TryGetValue(id, out var target) ? target
        : !id.StartsWith("farm:", StringComparison.Ordinal) && Cash.Contains(id) ? id : null;

    internal void MatchFarmCash(IEnumerable<FarmSessionExport> incoming, IEnumerable<LedgerLine> eligible,
        IReadOnlyDictionary<Guid, Guid> portable)
    {
        var source = incoming.SelectMany(session => FarmCashFacts.Read(session)
            .Select((cash, index) => (Key: CashFlowKeys.Farm(session.Id, index), Cash: cash)))
            .ToDictionary(row => row.Key, row => row.Cash, StringComparer.Ordinal);
        var targets = eligible.Where(line => line.FarmCash is not null)
            .GroupBy(line => OpportunityLedgerLinkExport.FarmKey(line.Key, portable), StringComparer.Ordinal);
        foreach (var group in targets)
        {
            if (group.Count() != 1 || !source.TryGetValue(group.Key, out var fact)) continue;
            var line = group.Single();
            var direction = fact.Kind == FarmCashKind.Cost ? CashDirection.Expense : CashDirection.Income;
            if (line.FarmCash == fact && line.Direction == direction) Aliases.Add(group.Key, line.Key);
        }
    }
}

// Farm cash projections have no immutable per-line ID. Reconstruct the exact source cash fact in projection order.
internal static class FarmCashFacts
{
    internal static IEnumerable<FarmCashLine> Read(FarmSessionExport session) => session.Facts.Select(fact => fact.Data switch
    {
        FarmLootSold sale => new FarmCashLine(FarmCashKind.Sale, sale.NetProceeds, fact.At,
            Channel: sale.Channel, ItemId: sale.ItemId, Quantity: sale.Quantity),
        FarmRawGoldRecorded gold => new FarmCashLine(FarmCashKind.RawGold, gold.Amount, fact.At),
        FarmCostRecorded cost => new FarmCashLine(FarmCashKind.Cost, cost.Amount, fact.At, cost.Category, Description: cost.Description),
        _ => null
    }).OfType<FarmCashLine>();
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
            targets.ExistingCash(id);

        void IndexRestoredFarmCash(FarmSessionExport session, FarmSessionId stream)
        {
            if (export.OpportunityLedgerLinks is not { Length: > 0 }) return;
            foreach (var (index, cash) in FarmCashFacts.Read(session).Index())
            {
                if (cash.CostCategory == FarmCostCategory.Deposits) continue;
                _restoredOpportunityCash[CashFlowKeys.Farm(session.Id, index)] = CashFlowKeys.Farm(stream.Value, index);
            }
        }
    }
}
