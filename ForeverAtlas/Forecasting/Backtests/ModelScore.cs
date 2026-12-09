using ForeverAtlas.Forecasting.Baselines;

namespace ForeverAtlas.Forecasting.Backtests;

/// <summary>
/// How one model did on one series over the evaluated cutoffs. Error fields are null when nothing was evaluated.
/// </summary>
/// <param name="ModelId">Model identifier.</param>
/// <param name="ModelVersion">Model version.</param>
/// <param name="IsBaseline">True for the naive baseline.</param>
/// <param name="Evaluated">Cutoffs with both a forecast and a realized price.</param>
/// <param name="MeanAbsoluteErrorCopper">Mean absolute error of the median forecast, in copper.</param>
/// <param name="MeanRelativeError">Mean absolute error relative to the realized price.</param>
/// <param name="MeanAbsoluteLogError">Mean absolute log error.</param>
/// <param name="IntervalCoverage">Share of realized prices inside the 10th to 90th percentile range; about 0.8 when calibrated.</param>
/// <param name="NaiveMeanAbsoluteErrorCopper">The naive baseline's mean absolute error on the same cutoffs.</param>
/// <param name="NaiveMeanRelativeError">The naive baseline's mean relative error on the same cutoffs.</param>
/// <param name="Verdict">Comparison with the naive baseline.</param>
public record ModelScore(
    string ModelId,
    string ModelVersion,
    bool IsBaseline,
    int Evaluated,
    double? MeanAbsoluteErrorCopper,
    double? MeanRelativeError,
    double? MeanAbsoluteLogError,
    double? IntervalCoverage,
    double? NaiveMeanAbsoluteErrorCopper,
    double? NaiveMeanRelativeError,
    NaiveVerdict Verdict);
