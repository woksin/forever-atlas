// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Market.Portfolio;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Opportunities.Plans.Outcomes;

/// <summary>A selectable or linked cash flow. A missing or excluded flow does not report an attributable amount.</summary>
public record OpportunityLedgerRow(string LedgerEntryId, LedgerOrigin? Origin, CharacterId? CharacterId,
    DateTimeOffset? At, string? Description, string? Copper, bool Suggested);

/// <summary>Realized results of the plan's confirmed links, separate from forecast, reserves and inventory valuation.</summary>
[ReadModel]
public record OpportunityOutcomes(string? ProceedsCopper, string? CostsCopper, string? RealizedCopper,
    OpportunityLedgerRow[] Linked, OpportunityLedgerRow[] Candidates)
{
    const int CandidateLimit = 100;
    static readonly TimeSpan _beforeAdoption = TimeSpan.FromDays(1);
    static readonly TimeSpan _afterAdoption = TimeSpan.FromDays(14);

    public static ISubject<IEnumerable<OpportunityOutcomes>> OutcomeForPlan(WorkspaceId workspaceId, OpportunityPlanId planId, IReadModels models) =>
        models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId && !workspace.IsDeleted && !workspace.IsDemo)
            .CombineLatest(models.Observe<OpportunityPlans>(plan => plan.WorkspaceId == workspaceId),
                (workspaces, plans) => workspaces.Any() ? plans.ToArray() : [])
            .Select(plans =>
            {
                if (plans.SingleOrDefault(plan => plan.Id == planId) is not { } plan)
                    return Observable.Return<IEnumerable<OpportunityOutcomes>>([]);
                var claimed = plans.SelectMany(other => other.LedgerEntryIds).ToHashSet(StringComparer.Ordinal);
                return LedgerStatement.ObserveLines(workspaceId, models)
                    .Select(lines => (IEnumerable<OpportunityOutcomes>)[For(plan, lines, claimed)]);
            })
            .Switch().AsLiveQuery();

    internal static OpportunityOutcomes For(OpportunityPlans plan, IEnumerable<LedgerLine> lines, IReadOnlySet<string> claimed)
    {
        var byId = lines.DistinctBy(line => line.Key).ToDictionary(line => line.Key, StringComparer.Ordinal);
        var linked = plan.LedgerEntryIds.Select(id => Row(id, byId.GetValueOrDefault(id))).ToArray();
        var known = plan.LedgerEntryIds.Select(id => byId.GetValueOrDefault(id)).OfType<LedgerLine>().Where(OpportunityLedgerCash.CanAttribute).ToArray();
        var proceeds = Sum(known, CashDirection.Income);
        var costs = -Sum(known, CashDirection.Expense);
        var realized = linked.Length == known.Length ? proceeds - costs : null;
        var candidates = byId.Values.Where(line => OpportunityLedgerCash.CanAttribute(line) && !claimed.Contains(line.Key))
            .Select(line => (Line: line, Match: Match(plan, line)))
            .OrderByDescending(candidate => candidate.Match).ThenByDescending(candidate => candidate.Line.At)
            .ThenBy(candidate => candidate.Line.Key, StringComparer.Ordinal).Take(CandidateLimit)
            .Select(candidate => Row(candidate.Line.Key, candidate.Line, candidate.Match > 0)).ToArray();
        return new(Copper(proceeds), Copper(costs), Copper(realized), linked, candidates);
    }

    static OpportunityLedgerRow Row(string id, LedgerLine? line, bool suggested = false) => new(id, line?.Origin, line?.CharacterId,
        line?.At, line?.Description, line is not null && OpportunityLedgerCash.CanAttribute(line) ? Copper(Net(line)) : null, suggested);

    static decimal? Sum(IEnumerable<LedgerLine> lines, CashDirection direction)
    {
        var matching = lines.Where(line => OutcomeDirection(line) == direction).ToArray();
        return matching.Length == 0 ? null : matching.Sum(Net);
    }

    static CashDirection OutcomeDirection(LedgerLine line) => line.TradeSide switch
    {
        TradeSide.Sell => CashDirection.Income,
        TradeSide.Buy => CashDirection.Expense,
        _ => line.Direction
    };

    static decimal Net(LedgerLine line) => (decimal)line.SignedCopper - line.ReturnedDepositCopper;
    static string? Copper(decimal? value) => value?.ToString(CultureInfo.InvariantCulture);

    static int Match(OpportunityPlans plan, LedgerLine line)
    {
        if (line.ItemId is not { } item || !WithinWindow(line.At - plan.AdoptedAt)) return 0;
        var claims = plan.ItemClaims.Where(claim => claim.ItemId == item).ToArray();
        if (claims.Length == 0) return plan.Scenario.ItemNumber == item ? 1 : 0;
        return CharacterMatch(line.CharacterId, claims);
    }

    static bool WithinWindow(TimeSpan relative) => relative >= -_beforeAdoption && relative <= _afterAdoption;

    static int CharacterMatch(CharacterId? cashOwner, OpportunityItemClaim[] claims)
    {
        if (cashOwner is null) return 1;
        if (claims.Any(claim => claim.CharacterId == cashOwner)) return 2;
        return claims.Any(claim => claim.CharacterId is null) ? 1 : 0;
    }
}
