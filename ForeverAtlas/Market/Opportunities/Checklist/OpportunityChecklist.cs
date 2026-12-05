// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text.Json.Serialization;
using ForeverAtlas.Market.Deals;
using ForeverAtlas.Market.Opportunities.Candidates;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Providers.Fixture;

namespace ForeverAtlas.Market.Opportunities.Checklist;

internal static class OpportunityChecklist
{
    internal const int MaximumItems = 20;
    internal const int LifetimeSeconds = 6 * 3600;
    const long MaxExactLuaInteger = 9007199254740991;

    internal static bool CanResolve(OpportunityPlans plan, MarketKey market, DateTimeOffset now) =>
        plan.HasActiveAllocations(now) && plan.Id.Value != Guid.Empty && plan.AdoptedAt <= now &&
        InMarket(plan.Scenario, market) && HasAdoptedVersion(plan);

    static bool InMarket(OpportunityPlanScenario scenario, MarketKey market) =>
        scenario.ItemNumber is > 0 && scenario.MarketKey == market &&
        market != FixtureMarketProvider.HordeMarketKey && market != FixtureMarketProvider.AllianceMarketKey;

    static bool HasAdoptedVersion(OpportunityPlans plan) =>
        PlanInputs.IsCandidateKey(plan.CandidateKey, plan.Scenario.Strategy) &&
        plan.Evidence is { } evidence && evidence.ValidUntil == plan.ValidUntil &&
        evidence.RetrievedAt <= plan.Scenario.EvaluatedAt && plan.Scenario.EvaluatedAt <= plan.AdoptedAt &&
        Guid.TryParseExact(evidence.Version, "D", out var version) && version != Guid.Empty;

    internal static OpportunityChecklistLine? LineFor(OpportunityPlans plan, OpportunityCandidate candidate,
        MarketKey market, DateTimeOffset now, long cacheExpiresAt)
    {
        if (!CanResolve(plan, market, now) || !MatchesPlan(plan, candidate, now)) return null;
        if (candidate.Acquisition is not { Units: > 0 and <= ScenarioValuation.MaxPositionUnits } acquisition ||
            ExactUnitCeiling(acquisition.MarginalAsk, acquisition.Units) is not { } price) return null;

        var expiresAt = Math.Min(cacheExpiresAt, plan.ValidUntil.ToUnixTimeSeconds());
        if (expiresAt <= now.ToUnixTimeSeconds()) return null;

        var age = now - candidate.Evidence.OldestObservedAt;
        return new(plan.Id.Value, plan.Scenario.ItemNumber!.Value, acquisition.Units, expiresAt, AgeBand(age),
            plan.Evidence!.CanExport() || IsOwnLocalEvidence(candidate.Evidence) ? price : null);
    }

    static bool MatchesPlan(OpportunityPlans plan, OpportunityCandidate candidate, DateTimeOffset now) =>
        !candidate.IsFixture && candidate.Status == nameof(OpportunityStatus.Available) && candidate.WorkspaceId == plan.WorkspaceId &&
        candidate.Id == plan.CandidateKey && candidate.EvaluatedAt <= now && MatchesScenario(plan.Scenario, candidate) &&
        MatchesEvidence(plan.Evidence!, candidate);

    static bool MatchesScenario(OpportunityPlanScenario scenario, OpportunityCandidate candidate) =>
        candidate.MarketKey == scenario.MarketKey && candidate.ItemNumber == scenario.ItemNumber &&
        candidate.Strategy == scenario.Strategy && candidate.ModelVersion == scenario.ModelVersion;

    static bool MatchesEvidence(OpportunityPlanEvidence saved, OpportunityCandidate candidate)
    {
        var current = candidate.Evidence;
        return candidate.Version == saved.Version && current.Coverage == nameof(BookCoverage.Complete) &&
            current.Source == saved.Source && current.SnapshotId == saved.SnapshotId && current.GameBuild == saved.GameBuild &&
            MatchesObservationTimes(saved, current, candidate.EvaluatedAt) && MatchesLineage(saved, current);
    }

    static bool MatchesObservationTimes(OpportunityPlanEvidence saved, CandidateEvidence current, DateTimeOffset evaluatedAt) =>
        current.ValidUntil == saved.ValidUntil && current.ObservedAt == saved.ObservedAt && current.RetrievedAt == saved.RetrievedAt &&
        current.OldestObservedAt > DateTimeOffset.UnixEpoch && current.OldestObservedAt <= current.ObservedAt &&
        current.ObservedAt <= current.RetrievedAt && current.RetrievedAt <= evaluatedAt;

    static bool MatchesLineage(OpportunityPlanEvidence saved, CandidateEvidence current) =>
        SameLineage(saved.Sources, current.Sources, current.Source) && SameLineage(saved.SnapshotIds, current.SnapshotIds, current.SnapshotId) &&
        current.Sources.All(source => source is not (FixtureMarketProvider.Id or "market-reset-fixture"));

    static bool SameLineage(string[]? saved, string[]? current, string latest) =>
        saved is not null && current is { Length: > 0 } && current.Contains(latest, StringComparer.Ordinal) &&
        current.All(entry => !string.IsNullOrWhiteSpace(entry)) && current.SequenceEqual(saved, StringComparer.Ordinal);

    /// <summary>Recognizes only observations imported from the player's own client: Forever Atlas addon data (including own mail) or a registered local scan. For same-machine addon export only; not a redistribution or persistence grant.</summary>
    static bool IsOwnLocalEvidence(CandidateEvidence evidence) =>
        evidence.Sources.All(source => source == "forever-atlas-addon" || OwnScanSources.Includes(new(source), false, false));

    static ChecklistUnitPrice? ExactUnitCeiling(CandidateAsk? ask, long acquiredUnits) =>
        ask is { Units: > 0 } && ask.Units <= acquiredUnits &&
        long.TryParse(ask.TotalCopper, NumberStyles.None, CultureInfo.InvariantCulture, out var total) &&
        total is > 0 and <= MaxExactLuaInteger ? new(total, ask.Units) : null;

    static string AgeBand(TimeSpan age) => age < TimeSpan.FromHours(1) ? "under-hour" :
        age < TimeSpan.FromDays(1) ? "under-day" : "day-or-more";
}

internal sealed record OpportunityChecklistLine(Guid PlanId, int ItemId, long Units, long ExpiresAt, string EvidenceAgeBand,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ChecklistUnitPrice? MaxUnitPrice);

internal sealed record ChecklistUnitPrice(long TotalCopper, long Units);
