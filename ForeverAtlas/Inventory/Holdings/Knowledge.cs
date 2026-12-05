using ForeverAtlas.Staleness;
using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Inventory.Holdings;

/// <summary>
/// How far an observation can be trusted now: known, stale or unknown. Unknown is never turned into zero.
/// </summary>
public static class Knowledge
{
    public const string Known = "known";
    public const string Stale = "stale";
    public const string Unknown = "unknown";

    // Matches the seven day rule of the account summary; see StalenessLimits.
    public const int StaleAfterDays = StalenessLimits.CharacterSectionDays;

    public static string Of(SectionCompleteness? completeness, DateTimeOffset? observedAt, DateTimeOffset now) =>
        completeness is null or SectionCompleteness.Unknown || observedAt is null ? Unknown :
        observedAt < now.AddDays(-StaleAfterDays) ? Stale : Known;
}
