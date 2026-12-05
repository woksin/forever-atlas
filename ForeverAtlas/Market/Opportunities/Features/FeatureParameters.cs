namespace ForeverAtlas.Market.Opportunities.Features;

internal sealed record FeatureParameters
{
    public int BaselineDays { get; init; } = 7;
    public int LowerBookUnits { get; init; } = 10;
    public int MaximumGapHours { get; init; } = 6;
    public decimal PriceJumpPercent { get; init; } = 25;
    public long MinimumJumpCopper { get; init; } = 1;
    public decimal CheapDepthDropPercent { get; init; } = 50;
    public int MinimumChangedUnits { get; init; } = 5;
    public decimal TotalDepthGrowthPercent { get; init; } = 50;
    public decimal ReferenceBandPercent { get; init; } = 10;

    internal bool IsValid => BaselineDays is >= 3 and <= 30 && LowerBookUnits > 0 && MaximumGapHours is > 0 and <= 24 &&
        PriceJumpPercent is > 0 and <= 1000 && MinimumJumpCopper > 0 && CheapDepthDropPercent is > 0 and <= 100 &&
        MinimumChangedUnits > 0 && TotalDepthGrowthPercent is > 0 and <= 1000 &&
        ReferenceBandPercent >= 0 && ReferenceBandPercent < PriceJumpPercent;

    internal decimal Band(long reference) => reference * (1 + ReferenceBandPercent / 100);
}
