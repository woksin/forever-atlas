namespace ForeverAtlas.Goals.Gold.Feasibility;

/// <summary>
/// How the gold a deadline asks for per day compares with the recorded ledger pace range. Advisory only.
/// </summary>
public enum GoldFeasibilityVerdict
{
    /// <summary>Observed gold or ledger evidence is missing, so nothing is concluded.</summary>
    Unknown = 0,

    /// <summary>Every usable ledger window is at or above the required gold per day.</summary>
    OnPace = 1,

    /// <summary>The required gold per day lies inside the recorded pace range.</summary>
    Borderline = 2,

    /// <summary>Every usable ledger window is below the required gold per day.</summary>
    Short = 3
}
