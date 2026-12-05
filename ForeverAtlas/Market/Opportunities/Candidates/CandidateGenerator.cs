using System.Globalization;
using System.Text.Json;
using ForeverAtlas.Market.Opportunities.Demand;
using ForeverAtlas.Market.Opportunities.Features;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;

using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Opportunities.Candidates;

internal enum StrategyType { Research, DiscountedInventory, PriceGapScenario, ResetResponse, RelistGap }

/// <summary>Unranked research screens, never recommendations or estimates of completed sales.</summary>
internal static class CandidateGenerator
{
    internal const string ModelVersion = "generic-v1";
    const int MaxPrefixTiers = 20;
    const decimal MinimumGapPercent = 15;
    const decimal MinimumDiscountPercent = 15;
    const long MaxBuyoutCopper = 100_000_000_000L;

    internal static IReadOnlyList<OpportunityCandidate> Generate(WorkspaceId workspace, OrderBookObservation book,
        MarketFeatureSnapshot? feature, DateTimeOffset asOf, bool isFixture)
    {
        if (workspace == WorkspaceId.NotSet) return [];
        var evidence = book.Evidence;
        var lineage = feature?.Lineage ?? new FeatureLineage([evidence.Source], [evidence.SnapshotId], evidence.ObservedAt, evidence.ObservedAt);
        if (!IsCurrent(evidence, asOf) || !HasPermittedLineage(lineage, evidence) || !MatchesScope(feature, workspace, book)) return [];

        var observedAsk = CurrentAsk(book);
        var provenance = EvidenceFor(book, lineage, CurrentDemand(feature, asOf));
        var version = Version(workspace, book, feature, provenance);
        return Signals(book, feature, asOf).Select(signal => new OpportunityCandidate(
            $"{book.Item.Value:D}~{signal.Strategy}", version, workspace, book.Market, book.Item, signal.Strategy.ToString(),
            signal.Status.ToString(), signal.Reason, asOf, ModelVersion, isFixture, provenance, observedAsk,
            Encode(feature?.ReferenceUnitCopper), feature?.DiscountToReferencePercent, Encode(book.SummaryMedianUnitCopper),
            book.Coverage == BookCoverage.Complete ? feature?.RefillUnitsPerHour : null,
            feature?.ObservationCount ?? 0, feature?.WarmingUp ?? true, signal.Acquisition)).ToArray();
    }

    static bool IsCurrent(BookEvidence evidence, DateTimeOffset asOf) => evidence.RetrievedAt <= asOf && evidence.ValidUntil > asOf;

    static bool HasPermittedLineage(FeatureLineage lineage, BookEvidence evidence) => lineage.Sources.Contains(evidence.Source) &&
        lineage.SnapshotIds.Contains(evidence.SnapshotId, StringComparer.Ordinal) &&
        lineage.Sources.All(source => SourceRights.CanPersist(source, SourceCapabilities.DerivedPersistence));

    static bool MatchesScope(MarketFeatureSnapshot? feature, WorkspaceId workspace, OrderBookObservation book) =>
        feature is null || (feature.Workspace == workspace && feature.Market == book.Market && feature.Item == book.Item);

    static DemandWindow[]? CurrentDemand(MarketFeatureSnapshot? feature, DateTimeOffset asOf) =>
        feature?.DemandWindows.Where(window => window.EndsAt > asOf).ToArray();

    static string Version(WorkspaceId workspace, OrderBookObservation book, MarketFeatureSnapshot? feature, CandidateEvidence provenance) =>
        MarketIdentifier.For(ModelVersion, [workspace.Value.ToString("D"), book.Market.Value, book.Item.Value.ToString("D"),
            book.Evidence.Source.Value, book.Evidence.SnapshotId, Encode(feature?.ReferenceUnitCopper) ?? "",
            feature?.DiscountToReferencePercent?.ToString(CultureInfo.InvariantCulture) ?? "",
            feature?.RefillUnitsPerHour?.ToString(CultureInfo.InvariantCulture) ?? "", feature?.Regime.ToString() ?? "",
            .. provenance.SnapshotIds, .. DemandVersion(provenance.DemandWindows)]).ToString("D");

    static IEnumerable<string> DemandVersion(DemandWindow[]? windows) => windows is { Length: > 0 } ? [JsonSerializer.Serialize(windows)] : [];

    static CandidateEvidence EvidenceFor(OrderBookObservation book, FeatureLineage lineage, DemandWindow[]? windows)
    {
        var evidence = book.Evidence;
        return new(evidence.Source.Value, evidence.SnapshotId, evidence.GameBuild, book.Coverage.ToString(),
            evidence.ObservedAt, evidence.RetrievedAt, evidence.ValidUntil, lineage.Sources.Select(source => source.Value).ToArray(),
            lineage.SnapshotIds.ToArray(), lineage.OldestObservedAt,
            windows is not { Length: > 0 } && lineage.Sources.All(source => SourceRights.CanShowToAi(source, SourceCapabilities.DerivedPersistence)))
        {
            DemandWindows = windows is { Length: > 0 } ? windows : null
        };
    }

    static IReadOnlyList<Signal> Signals(OrderBookObservation book, MarketFeatureSnapshot? feature, DateTimeOffset asOf)
    {
        if (book.Coverage != BookCoverage.Complete)
            return [new(StrategyType.Research, OpportunityStatus.Unknown, nameof(OpportunityReason.DepthUnavailable))];

        var candidates = new List<Signal>();
        if (RegimeSignal(feature?.Regime) is { } regime) candidates.Add(regime);
        var discount = AcquisitionWalker.Walk(book, AcquisitionStrategy.FixedQuantity, 1, asOf);
        if (discount.Fill is { } fill && discount.Status == OpportunityStatus.Available && IsDiscounted(fill, feature?.ReferenceUnitCopper))
            candidates.Add(new(StrategyType.DiscountedInventory, OpportunityStatus.Available, "BuyoutOnly", Acquisition(fill, null)));
        if (PrefixSignal(book, asOf, feature?.ReferenceUnitCopper) is { } gap) candidates.Add(gap);
        if (candidates.Count == 0 && discount.Reason == OpportunityReason.OwnershipUnverified)
            candidates.Add(new(StrategyType.Research, OpportunityStatus.Blocked, nameof(OpportunityReason.OwnershipUnverified)));
        return candidates;
    }

    static Signal? RegimeSignal(MarketRegime? regime) => regime switch
    {
        MarketRegime.ResetEpisode or MarketRegime.SupplyShock => new(StrategyType.ResetResponse, OpportunityStatus.Unknown, regime.ToString()!),
        MarketRegime.OwnRelist => new(StrategyType.RelistGap, OpportunityStatus.Unknown, nameof(MarketRegime.OwnRelist)),
        _ => null
    };

    static bool IsDiscounted(AcquisitionFill fill, long? baseline) => baseline is > 0 && fill.CostCopper <= MaxBuyoutCopper &&
        100m * fill.CostCopper <= (100m - MinimumDiscountPercent) * baseline.Value * fill.Units;

    static Signal? PrefixSignal(OrderBookObservation book, DateTimeOffset asOf, long? reference)
    {
        if (BestPrefix(book) is not { } tiers) return null;
        return AcquisitionWalker.Walk(book, AcquisitionStrategy.PriceGapScenario, tiers, asOf) is { Status: OpportunityStatus.Available, Fill: { } prefix }
            ? new(StrategyType.PriceGapScenario, OpportunityStatus.Available, "StaticBook", Acquisition(prefix, tiers, reference)) : null;
    }

    static CandidateAsk? CurrentAsk(OrderBookObservation book) => book.Coverage switch
    {
        BookCoverage.SummaryOnly when book.SummaryLowestUnitCopper is { } lowest => Ask(new(lowest, 1)),
        BookCoverage.Complete or BookCoverage.Partial when book.ExecutionMode == LotExecutionMode.DivisibleUnits && book.Levels.Count > 0 =>
            Ask(new(book.Levels[0].UnitCopper, 1)),
        BookCoverage.Complete or BookCoverage.Partial when book.Buyouts.Count > 0 => Ask(book.Buyouts[0].Ask),
        _ => null
    };

    static int? BestPrefix(OrderBookObservation book)
    {
        if (!HasClearPrefix(book)) return null;

        long cost = 0, units = 0;
        decimal bestGap = 0;
        int? best = null;
        var tiers = PriceTiers(book).Take(MaxPrefixTiers + 1).ToArray();
        for (var index = 0; index + 1 < tiers.Length; index++)
        {
            var tier = tiers[index];
            cost = checked(cost + tier.Cost);
            units = checked(units + tier.Units);
            if (cost > MaxBuyoutCopper || units > ScenarioValuation.MaxPositionUnits) break;
            var gap = GapPercent(tier.Ask, tiers[index + 1].Ask);
            if (gap < MinimumGapPercent || gap <= bestGap) continue;
            bestGap = gap;
            best = index + 1;
        }
        return best;
    }

    static bool HasClearPrefix(OrderBookObservation book) => book.ExecutionMode == LotExecutionMode.DivisibleUnits
        ? book.DivisibleOwnershipVerified : book.Buyouts.All(lot => lot.IsOwnedByPlayer is false);

    static IEnumerable<PriceTier> PriceTiers(OrderBookObservation book)
    {
        if (book.ExecutionMode == LotExecutionMode.DivisibleUnits)
            return book.Levels.Select(level => new PriceTier(new(level.UnitCopper, 1), level.Quantity, checked(level.UnitCopper * level.Quantity)));

        // The normalized order is exact. Group equal rational asks without splitting whole lots.
        return book.Buyouts.GroupBy(lot => RationalKey(lot.Ask)).Select(lots =>
            new PriceTier(lots.First().Ask, lots.Sum(lot => (long)lot.Quantity), lots.Sum(lot => lot.TotalBuyoutCopper!.Value)));
    }

    static (long Copper, long Units) RationalKey(UnitAsk ask)
    {
        var total = ask.TotalCopper;
        var units = ask.Units;
        while (units != 0) (total, units) = (units, total % units);
        return (ask.TotalCopper / total, ask.Units / total);
    }

    static decimal GapPercent(UnitAsk marginal, UnitAsk next) =>
        100m * (decimal)((Int128)next.TotalCopper * marginal.Units - (Int128)marginal.TotalCopper * next.Units) /
        (decimal)((Int128)marginal.TotalCopper * next.Units);

    static CandidateAcquisition Acquisition(AcquisitionFill fill, int? tiers, long? reference = null) =>
        new(Copper(fill.CostCopper), fill.Units, tiers, Ask(fill.Average), Ask(fill.MarginalAsk),
            fill.NextAsk is { } next ? Ask(next) : null, fill.GapPercent,
            fill.NextAsk is { } ask && reference is > 0 ? GapPercent(new(reference.Value, 1), ask) : null);

    static CandidateAsk Ask(UnitAsk ask) => new(Copper(ask.TotalCopper), ask.Units,
        ask.TotalCopper % ask.Units == 0 ? Copper(ask.TotalCopper / ask.Units) : null);

    static string? Encode(long? value) => value is { } copper ? Copper(copper) : null;

    static string Copper(long value) => value.ToString(CultureInfo.InvariantCulture);

    sealed record Signal(StrategyType Strategy, OpportunityStatus Status, string Reason, CandidateAcquisition? Acquisition = null);

    readonly record struct PriceTier(UnitAsk Ask, long Units, long Cost);
}
