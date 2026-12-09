namespace ForeverAtlas.Market;

/// <summary>
/// The kind of evidence behind a stored value (spec §9.3). Kept on every observation so unlike evidence is never presented as equal.
/// </summary>
public static class FactTypes
{
    public const string Official = "official";
    public const string Observed = "observed";
    public const string Inferred = "inferred";
    public const string Estimated = "estimated";
    public const string Community = "community";
    public const string Manual = "manual";

    /// <summary>Synthetic demo data. Never a statement about a real market.</summary>
    public const string Fixture = "fixture";
}
