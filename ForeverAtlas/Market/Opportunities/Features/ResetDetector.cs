namespace ForeverAtlas.Market.Opportunities.Features;

internal sealed record ResetAssessment(MarketRegime Regime, string Reason, ResetEpisode? Episode = null);

internal sealed record ResetEpisode(DateTimeOffset StartedAt, ReferenceBaseline Baseline, MarketRegime Regime, string Reason);

/// <summary>Classifies observed changes, not auction outcomes or sellers' intentions.</summary>
internal static class ResetDetector
{
    internal static ResetAssessment Compare(FeatureBook previous, FeatureBook current, Func<ReferenceBaseline> baseline,
        ResetEpisode? active, FeatureParameters parameters)
    {
        if (current.At - previous.At > TimeSpan.FromHours(parameters.MaximumGapHours))
            return new(MarketRegime.SourceOutage, "ObservationGap");
        if (!current.IsConsecutiveWith(previous, parameters))
            return new(MarketRegime.Unknown, "InsufficientEvidence");
        if (current.Ask is not { } now)
            return new(MarketRegime.Unknown, "NoExecutableAsk");
        if (active?.Baseline.UnitCopper is { } reference)
            return now <= parameters.Band(reference)
                ? new(MarketRegime.Normal, "ReturnedToReferenceBand")
                : new(active.Regime, "ElevatedAskPersists", active);

        return AssessJump(previous, current, now, baseline, parameters);
    }

    static ResetAssessment AssessJump(FeatureBook previous, FeatureBook current, decimal now, Func<ReferenceBaseline> baseline,
        FeatureParameters parameters)
    {
        if (previous.Ask is not { } prior)
            return new(MarketRegime.Unknown, "NoPriorExecutableAsk");
        var jump = now - prior;
        if (jump < parameters.MinimumJumpCopper || jump / prior * 100 < parameters.PriceJumpPercent)
            return new(MarketRegime.Normal, "NoMaterialPriceJump");

        var historical = baseline();
        if (historical.UnitCopper is { } copper && DetectDepthLoss(previous, current, historical, parameters.Band(copper), parameters) is { } episode)
            return new(episode.Regime, episode.Reason, episode);

        return ClassifyGrowth(previous, current, historical, parameters);
    }

    static ResetEpisode? DetectDepthLoss(FeatureBook previous, FeatureBook current, ReferenceBaseline historical, decimal band,
        FeatureParameters parameters)
    {
        var previousCheap = previous.DepthBelow(band);
        var cheapRemoved = previousCheap - current.DepthBelow(band);
        if (previousCheap == 0 || cheapRemoved < parameters.MinimumChangedUnits ||
            (decimal)cheapRemoved / previousCheap * 100 < parameters.CheapDepthDropPercent)
            return null;

        var own = OwnRelist(previous, current, band, cheapRemoved);
        var other = current.CanMeasureCompetition && current.Rows.Any(row => row.UnitCopper > band && row.IsOwned == false);
        var regime = own ? MarketRegime.OwnRelist : other ? MarketRegime.ResetEpisode : MarketRegime.SupplyShock;
        var reason = own ? "PossibleOwnRelist" : "PossibleResetOrSupplyShock";
        return new(current.At, historical, regime, reason);
    }

    static ResetAssessment ClassifyGrowth(FeatureBook previous, FeatureBook current, ReferenceBaseline historical,
        FeatureParameters parameters)
    {
        var oldDepth = previous.TotalDepth;
        var growth = current.TotalDepth - oldDepth;
        if (oldDepth > 0 && growth >= parameters.MinimumChangedUnits && (decimal)growth / oldDepth * 100 >= parameters.TotalDepthGrowthPercent)
            return new(MarketRegime.SupplyShock, "RepricingOrListingAnomaly");
        return historical.UnitCopper is null ? new(MarketRegime.Unknown, "ReferenceUnavailable") : new(MarketRegime.Normal, "NoMaterialCheapDepthLoss");
    }

    static bool OwnRelist(FeatureBook previous, FeatureBook current, decimal band, long cheapRemoved)
    {
        if (!previous.CanMeasureCompetition || !current.CanMeasureCompetition) return false;

        // Recognize matching movements of confirmed own units, not a seller identity or a confirmed relist/sale.
        long OwnUnits(FeatureBook book, bool cheap) => book.Rows
            .Where(row => row.IsOwned == true && (row.UnitCopper <= band) == cheap).Sum(row => row.Units);
        return OwnUnits(previous, true) - OwnUnits(current, true) >= cheapRemoved &&
               OwnUnits(current, false) - OwnUnits(previous, false) >= cheapRemoved;
    }
}
