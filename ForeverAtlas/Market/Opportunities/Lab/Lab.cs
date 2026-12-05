using System.Globalization;
using ForeverAtlas.Market.Opportunities.Fixture;

namespace ForeverAtlas.Market.Opportunities.Lab;

/// <summary>Public synthetic books for the lab. This query never reads the workspace or market catalog.</summary>
[ReadModel]
public record OpportunityDemoBooks(OpportunityStatus Status, OpportunityReason Reason, OpportunityBookView[] Books)
{
    public static OpportunityDemoBooks ListOpportunityDemoBooks(OpportunityFixtureSource source) => source.Enabled
        ? new(OpportunityStatus.Available, OpportunityReason.None, source.Books.Select(book => OpportunityBookView.From(book, source)).ToArray())
        : new(OpportunityStatus.Blocked, OpportunityReason.DemoDisabled, []);
}

public record OpportunityBookView(MarketKey MarketKey, MarketItemId ItemId, string Sample, string ExecutionMode,
    BookEvidenceView Evidence, OpportunityDepthRow[] Rows, int BidOnlyListings, ScenarioPreset Preset)
{
    internal static OpportunityBookView From(FixtureBook fixture, OpportunityFixtureSource source)
    {
        var book = fixture.Book;
        var depth = book.Levels.Select(level => (Ask: new UnitAsk(level.UnitCopper, 1), Units: level.Quantity, Id: (string?)null,
            Total: checked(level.UnitCopper * level.Quantity)))
            .Concat(book.Buyouts.Select(lot => (lot.Ask, (long)lot.Quantity, lot.Id, lot.TotalBuyoutCopper!.Value)));
        var cumulative = 0L;
        return new(book.Market, book.Item, fixture.Sample, book.ExecutionMode.ToString(),
            BookEvidenceView.From(book, source, fixture.AsOf),
            depth.Select(row => new OpportunityDepthRow(UnitAskView.From(row.Ask), row.Units, row.Id, CopperWire.Encode(row.Total),
                CopperWire.Encode(cumulative = checked(cumulative + row.Total)))).ToArray(),
            book.BidOnly.Count,
            new(fixture.Strategy, fixture.Amount, fixture.HorizonHours, CopperWire.Encode(fixture.CapCopper), CopperWire.Encode(fixture.TargetCopper),
                CopperWire.Encode(fixture.FallbackCopper), fixture.FeeBasisPoints, CopperWire.Encode(fixture.LostFeesCopper),
                CopperWire.Encode(fixture.OpenDepositCopper), fixture.BaseTargetUnits, fixture.OptimisticTargetUnits));
    }
}

public record BookEvidenceView(string Source, string SnapshotId, string GameBuild, string Coverage, string[] Capabilities,
    bool IsSynthetic, DateTimeOffset ObservedAt, DateTimeOffset RetrievedAt, DateTimeOffset ValidUntil, DateTimeOffset AsOf)
{
    internal static BookEvidenceView From(OrderBookObservation book, OpportunityFixtureSource source, DateTimeOffset asOf) =>
        new(book.Evidence.Source.Value, book.Evidence.SnapshotId, book.Evidence.GameBuild, book.Coverage.ToString(),
            source.Descriptor.Capabilities.Where(capability => capability.Implemented).Select(capability => capability.Name).ToArray(),
            source.Descriptor.IsFixture, book.Evidence.ObservedAt, book.Evidence.RetrievedAt, book.Evidence.ValidUntil, asOf);
}

public record OpportunityDepthRow(UnitAskView UnitAsk, long Quantity, string? LotId, string TotalCopper, string CumulativeCopper);

public record UnitAskView(string TotalCopper, long Units, string? WholeUnitCopper)
{
    internal static UnitAskView From(UnitAsk ask) => new(CopperWire.Encode(ask.TotalCopper), ask.Units,
        ask.TotalCopper % ask.Units == 0 ? CopperWire.Encode(ask.TotalCopper / ask.Units) : null);
}

public record ScenarioPreset(AcquisitionStrategy Strategy, int Amount, int HorizonHours, string CashCapCopper, string TargetCopper,
    string FallbackCopper, int FeeBasisPoints, string LostFeesCopper, string OpenDepositCopper, int BaseTargetUnits, int OptimisticTargetUnits);

/// <summary>Single bounded read-only calculation, with separate cash and inventory outcomes.</summary>
[ReadModel]
public record OpportunityScenario(OpportunityStatus Status, OpportunityReason Reason, BookEvidenceView? Evidence,
    OpportunityAcquisitionView? Acquisition, string? CashRequiredCopper, ScenarioAssumptionsView? Assumptions,
    ScenarioOutcomeView[] Outcomes, long? MinimumTargetUnits, string? BreakEvenUnitCopper, bool RankedPurchaseAllowed)
{
    // The method is the Arc boundary; the caller never supplies provider observations, ownership, or replay timestamps.
    public static OpportunityScenario EvaluateOpportunityScenario(MarketKey marketKey, MarketItemId itemId,
        AcquisitionStrategy strategy, int amount, string cashCapCopper, int horizonHours, string? targetCopper, string? fallbackCopper,
        int feeBasisPoints, string lostFeesCopper, string openDepositCopper, int baseTargetUnits, int optimisticTargetUnits,
        bool liquidateFallback, bool replayExpired, OpportunityFixtureSource source)
    {
        if (!source.Enabled) return Empty(OpportunityStatus.Blocked, OpportunityReason.DemoDisabled);
        if (marketKey?.Value is not { Length: > 0 and <= 120 } || itemId is null ||
            !ScenarioInputs.TryCreate(cashCapCopper, horizonHours, new(targetCopper, fallbackCopper),
                new(feeBasisPoints, lostFeesCopper, openDepositCopper), new(baseTargetUnits, optimisticTargetUnits, liquidateFallback), out var inputs))
            return Empty(OpportunityStatus.Blocked, OpportunityReason.InvalidInputs);
        if (source.Find(marketKey, itemId) is not { } fixture)
            return Empty(OpportunityStatus.Unknown, OpportunityReason.BookUnavailable);

        var book = fixture.Book;
        var asOf = replayExpired ? book.Evidence.ValidUntil : fixture.AsOf;
        var evidence = BookEvidenceView.From(book, source, asOf);
        try
        {
            return Evaluate(book, evidence, strategy, amount, inputs);
        }
        catch (OverflowException)
        {
            return Empty(OpportunityStatus.Blocked, OpportunityReason.OutOfRange, evidence);
        }
    }

    static OpportunityScenario Evaluate(OrderBookObservation book, BookEvidenceView evidence, AcquisitionStrategy strategy,
        int amount, ScenarioInputs inputs)
    {
        var acquisition = AcquisitionWalker.Walk(book, strategy, amount, evidence.AsOf);
        var result = Empty(acquisition.Status, acquisition.Reason, evidence);
        if (acquisition.Fill is not { } fill) return result;
        result = result with { Acquisition = OpportunityAcquisitionView.From(fill, strategy) };
        if (acquisition.Status != OpportunityStatus.Available) return result;

        var requiredCash = checked(fill.CostCopper + inputs.Fees.ReservedCopper);
        result = result with { CashRequiredCopper = CopperWire.Encode(requiredCash) };
        if (requiredCash > inputs.CapCopper) return result.Block(OpportunityReason.CashCapExceeded);
        if (fill.Units > ScenarioValuation.MaxPositionUnits) return result.Block(OpportunityReason.OutOfRange);
        if (inputs.OptimisticUnits > fill.Units) return result.Block(OpportunityReason.SellThroughExceedsFill);
        if (inputs.Prices is not { } prices) return result.Block(OpportunityReason.ExitAssumptionsRequired);

        var valuation = ScenarioValuation.Calculate(fill.Units, new(fill.CostCopper), prices, inputs.Fees,
            inputs.BaseUnits, inputs.OptimisticUnits, inputs.LiquidateFallback);
        return result with
        {
            Assumptions = ScenarioAssumptionsView.From(inputs, prices),
            Outcomes = valuation.Outcomes.Select(ScenarioOutcomeView.From).ToArray(),
            MinimumTargetUnits = valuation.MinimumTargetUnits,
            BreakEvenUnitCopper = valuation.BreakEvenUnitCopper is { } copper ? CopperWire.Encode(copper) : null
        };
    }

    OpportunityScenario Block(OpportunityReason reason) => this with { Status = OpportunityStatus.Blocked, Reason = reason };

    static OpportunityScenario Empty(OpportunityStatus status, OpportunityReason reason, BookEvidenceView? evidence = null) =>
        new(status, reason, evidence, null, null, null, [], null, null, RankedPurchaseAllowed: false);
}

public record OpportunityAcquisitionView(long Units, long UnfilledUnits, long ExcessUnits, string CostCopper, UnitAskView Average,
    UnitAskView MarginalAsk, UnitAskView? NextAsk, OpportunityStatus NextAskStatus, decimal? GapPercent, string[] LotIds)
{
    internal static OpportunityAcquisitionView From(AcquisitionFill fill, AcquisitionStrategy strategy)
    {
        var next = fill.NextAsk is { } ask ? UnitAskView.From(ask) : null;
        var status = next is not null ? OpportunityStatus.Available :
            strategy == AcquisitionStrategy.PriceGapScenario ? OpportunityStatus.Unknown : OpportunityStatus.NotApplicable;
        return new(fill.Units, fill.UnfilledUnits, fill.ExcessUnits, CopperWire.Encode(fill.CostCopper),
            UnitAskView.From(fill.Average), UnitAskView.From(fill.MarginalAsk), next, status, fill.GapPercent,
            fill.Lots.Select(lot => lot.Id).OfType<string>().ToArray());
    }
}

public record ScenarioAssumptionsView(int HorizonHours, string CashCapCopper, string TargetCopper, string FallbackCopper,
    int FeeBasisPoints, string LostFeesCopper, string OpenDepositCopper, bool LiquidateFallback, bool FeesVerified, string ModelVersion)
{
    internal static ScenarioAssumptionsView From(ScenarioInputs inputs, SalePrices prices) => new(inputs.HorizonHours,
        CopperWire.Encode(inputs.CapCopper), CopperWire.Encode(prices.TargetCopper), CopperWire.Encode(prices.FallbackCopper),
        inputs.Fees.BasisPoints, CopperWire.Encode(inputs.Fees.LostCopper), CopperWire.Encode(inputs.Fees.OpenDepositCopper),
        inputs.LiquidateFallback, FeesVerified: false, "demo-1");
}

public record ScenarioOutcomeView(ScenarioKind Kind, long TargetUnits, long UnsoldUnits, string SaleNetCopper,
    string FallbackSaleNetCopper, string ResidualCopper, string CashDeltaCopper, string EconomicGainCopper)
{
    internal static ScenarioOutcomeView From(ScenarioOutcome outcome) => new(outcome.Kind, outcome.TargetUnits, outcome.UnsoldUnits,
        CopperWire.Encode(outcome.SaleNetCopper), CopperWire.Encode(outcome.FallbackSaleNetCopper), CopperWire.Encode(outcome.ResidualCopper),
        CopperWire.Encode(outcome.CashDeltaCopper), CopperWire.Encode(outcome.EconomicGainCopper));
}

internal sealed record ScenarioInputs(long CapCopper, int HorizonHours, SalePrices? Prices, FeeAssumptions Fees, SellThroughInput SellThrough)
{
    internal int BaseUnits => SellThrough.BaseUnits;
    internal int OptimisticUnits => SellThrough.OptimisticUnits;
    internal bool LiquidateFallback => SellThrough.LiquidateFallback;

    internal static bool TryCreate(string cap, int horizon, SalePriceInput sale, FeeInput fee,
        SellThroughInput sellThrough, out ScenarioInputs inputs)
    {
        inputs = null!;
        if (horizon is not (2 or 6 or 24 or 72 or 168) || !sellThrough.IsValid || !CopperWire.TryParse(cap, out var capCopper))
            return false;
        if (!sale.TryParse(out var prices) || !fee.TryParse(out var fees)) return false;
        inputs = new(capCopper, horizon, prices, fees, sellThrough);
        return true;
    }
}

internal sealed record SellThroughInput(int BaseUnits, int OptimisticUnits, bool LiquidateFallback)
{
    internal bool IsValid => BaseUnits >= 0 && OptimisticUnits >= BaseUnits && OptimisticUnits <= ScenarioValuation.MaxPositionUnits;
}

internal sealed record SalePriceInput(string? Target, string? Fallback)
{
    internal bool TryParse(out SalePrices? prices)
    {
        prices = null;
        if (!CopperWire.TryReadOptional(Target, out var target) || target == 0 || !CopperWire.TryReadOptional(Fallback, out var fallback))
            return false;
        prices = SalePrices.Select(target, fallback);
        return true;
    }
}

internal sealed record FeeInput(int Rate, string Lost, string Open)
{
    internal bool TryParse(out FeeAssumptions assumptions)
    {
        assumptions = null!;
        if (Rate is < 0 or > FeeAssumptions.BasisPointScale || !CopperWire.TryParse(Lost, out var lost) || !CopperWire.TryParse(Open, out var open))
            return false;
        assumptions = new(Rate, lost, open);
        return true;
    }
}

static class CopperWire
{
    const long MaxInputCopper = 100_000_000_000L;

    internal static string Encode(long copper) => copper.ToString(CultureInfo.InvariantCulture);

    internal static bool TryParse(string? value, out long copper)
    {
        copper = 0;
        return value is { Length: > 0 and <= 12 } && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out copper) &&
            copper <= MaxInputCopper;
    }

    internal static bool TryReadOptional(string? value, out long? copper)
    {
        copper = null;
        if (string.IsNullOrEmpty(value)) return true;
        if (!TryParse(value, out var parsed)) return false;
        copper = parsed;
        return true;
    }
}
