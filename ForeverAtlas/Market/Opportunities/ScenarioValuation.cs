namespace ForeverAtlas.Market.Opportunities;

/// <summary>Explicit price sensitivities, not sales inferred from an ask or an assumed undercut.</summary>
internal sealed record SalePrices(long TargetCopper, long FallbackCopper)
{
    internal static SalePrices? Select(long? target, long? fallback) =>
        target is > 0 && fallback is >= 0 ? new(target.Value, fallback.Value) : null;
}

/// <summary>Illustrative fee schedule, rounded down once per sale leg; not a verified game rule.</summary>
internal sealed record FeeAssumptions(int BasisPoints, long LostCopper, long OpenDepositCopper)
{
    internal const int BasisPointScale = 10_000;
    internal bool IsValid => BasisPoints is >= 0 and <= BasisPointScale && LostCopper >= 0 && OpenDepositCopper >= 0;
    internal long NetRate => BasisPointScale - BasisPoints;
    internal long ReservedCopper => checked(LostCopper + OpenDepositCopper);

    internal long NetProceeds(long units, long priceCopper)
    {
        var gross = checked(units * priceCopper);
        return checked((long)((Int128)gross * NetRate / BasisPointScale));
    }
}

internal sealed record PositionCost(long CashCopper, long OpportunityCopper = 0)
{
    internal long EconomicCopper => checked(CashCopper + OpportunityCopper);
}

internal sealed record ScenarioOutcome(ScenarioKind Kind, long TargetUnits, long UnsoldUnits, long SaleNetCopper,
    long FallbackSaleNetCopper, long ResidualCopper, long CashDeltaCopper, long EconomicGainCopper);

internal sealed record ScenarioResults(ScenarioOutcome[] Outcomes, long? MinimumTargetUnits, long? BreakEvenUnitCopper);

internal sealed record ScenarioTerms(long CapCopper, SalePrices? Prices, FeeAssumptions Fees, int BaseSold, int OptimisticSold, bool LiquidateFallback);

internal sealed record PositionEvaluation(long CashRequiredCopper, OpportunityReason Reason, ScenarioResults? Valuation = null);

internal static class ScenarioValuation
{
    // Covers the whole-lot overbuy bound (target plus at most a single max-size lot).
    internal const int MaxPositionUnits = AcquisitionWalker.MaxRequestedUnits + OrderBookObservation.MaxLotQuantity;

    internal static PositionEvaluation EvaluatePosition(long units, PositionCost cost, ScenarioTerms terms)
    {
        var cashRequired = checked(cost.CashCopper + terms.Fees.ReservedCopper);
        if (cashRequired > terms.CapCopper) return new(cashRequired, OpportunityReason.CashCapExceeded);
        if (units > MaxPositionUnits) return new(cashRequired, OpportunityReason.OutOfRange);
        if (terms.OptimisticSold > units) return new(cashRequired, OpportunityReason.SellThroughExceedsFill);
        if (terms.Prices is not { } prices) return new(cashRequired, OpportunityReason.ExitAssumptionsRequired);

        return new(cashRequired, OpportunityReason.None, Calculate(units, cost, prices, terms.Fees,
            terms.BaseSold, terms.OptimisticSold, terms.LiquidateFallback));
    }

    static ScenarioResults Calculate(long units, PositionCost cost, SalePrices prices, FeeAssumptions fees,
        int baseSold, int optimisticSold, bool liquidateFallback)
    {
        if (units is <= 0 or > MaxPositionUnits || baseSold < 0 || optimisticSold < baseSold || optimisticSold > units ||
            cost.CashCopper < 0 || cost.OpportunityCopper < 0 || !fees.IsValid || prices.TargetCopper <= 0 || prices.FallbackCopper < 0)
            throw new ArgumentException("Invalid scenario assumptions.");

        return new(
            [
                Value(ScenarioKind.Collapse, 0),
                Value(ScenarioKind.Base, baseSold),
                Value(ScenarioKind.Optimistic, optimisticSold),
                Value(ScenarioKind.AllAtTarget, units)
            ],
            MinimumTargetUnits(units, cost, prices, fees),
            BreakEvenUnitCopper(units, cost, fees));

        ScenarioOutcome Value(ScenarioKind kind, long sold) =>
            Evaluate(kind, units, sold, cost, prices, fees, liquidateFallback);
    }

    static ScenarioOutcome Evaluate(ScenarioKind kind, long units, long sold, PositionCost cost, SalePrices prices,
        FeeAssumptions fees, bool liquidateFallback)
    {
        var sale = fees.NetProceeds(sold, prices.TargetCopper);
        var recovery = fees.NetProceeds(units - sold, prices.FallbackCopper);
        var fallbackSale = liquidateFallback ? recovery : 0;
        var residual = liquidateFallback ? 0 : recovery;
        return checked(new ScenarioOutcome(kind, sold, liquidateFallback ? 0 : units - sold, sale, fallbackSale, residual,
            sale + fallbackSale - cost.CashCopper - fees.LostCopper - fees.OpenDepositCopper,
            sale + recovery - cost.EconomicCopper - fees.LostCopper));
    }

    static long? MinimumTargetUnits(long units, PositionCost cost, SalePrices prices, FeeAssumptions fees)
    {
        var required = checked(cost.EconomicCopper + fees.LostCopper);
        // Small bounded position: evaluate exact discrete legs, including their separate rounding.
        for (var sold = 0L; sold <= units; sold++)
            if (checked(fees.NetProceeds(sold, prices.TargetCopper) + fees.NetProceeds(units - sold, prices.FallbackCopper)) >= required)
                return sold;
        return null;
    }

    static long? BreakEvenUnitCopper(long units, PositionCost cost, FeeAssumptions fees)
    {
        var required = checked(cost.EconomicCopper + fees.LostCopper);
        if (required == 0) return 1; // Positive auction price input.
        if (fees.NetRate == 0) return null;
        var divisor = checked(units * fees.NetRate);
        var ceiling = checked(((Int128)required * FeeAssumptions.BasisPointScale + divisor - 1) / divisor);
        // A price whose gross would not fit in integer copper cannot be evaluated by this model.
        return checked(ceiling * units) <= long.MaxValue ? (long)ceiling : null;
    }
}
