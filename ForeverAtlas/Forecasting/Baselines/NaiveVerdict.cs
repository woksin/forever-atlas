namespace ForeverAtlas.Forecasting.Baselines;

/// <summary>
/// How a model compares with the naive last-observation forecast over the evaluated cutoffs.
/// </summary>
public enum NaiveVerdict
{
    /// <summary>The model is the naive baseline itself.</summary>
    Baseline,

    /// <summary>Too few evaluated cutoffs to say anything.</summary>
    NotEvaluated,

    BeatsNaive,

    NoBetterThanNaive
}
