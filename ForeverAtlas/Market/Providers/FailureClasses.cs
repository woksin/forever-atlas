namespace ForeverAtlas.Market.Providers;

/// <summary>
/// Why a provider call produced no usable data. Kept apart so the remediation shown to the user can differ.
/// </summary>
public static class FailureClasses
{
    public const string Disabled = "disabled";
    public const string UnknownProvider = "unknown-provider";
    public const string NotSupported = "not-supported";
    public const string Unavailable = "unavailable";
    public const string RateLimited = "rate-limited";
    public const string RefreshCooldown = "refresh-cooldown";
    public const string Unauthorized = "unauthorized";
    public const string SchemaChanged = "schema-changed";
    public const string NoData = "no-data";
}
