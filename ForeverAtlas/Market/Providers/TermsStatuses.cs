namespace ForeverAtlas.Market.Providers;

public static class TermsStatuses
{
    /// <summary>Own synthetic data: no third-party terms apply.</summary>
    public const string NotApplicable = "not-applicable";

    /// <summary>Terms were read and the declared use is permitted.</summary>
    public const string Reviewed = "reviewed";

    /// <summary>Terms were not reviewed. Automatic ingestion stays off.</summary>
    public const string Unreviewed = "unreviewed";

    /// <summary>No verified permission for the planned use.</summary>
    public const string Unverified = "unverified";
}
