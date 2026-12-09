namespace ForeverAtlas.Staleness;

/// <summary>
/// The one table of staleness limits per evidence source (B-391, ADR 0190). The frontend mirror is Design/evidence.ts;
/// change both together. A limit that differs from another on purpose says why next to its value.
/// </summary>
public static class StalenessLimits
{
    /// <summary>Character sections (gold, bags, bank, equipment, lockouts): observed longer ago than this is stale. One import per week keeps the account usable; this is the account summary rule.</summary>
    public const int CharacterSectionDays = 7;

    /// <summary>Recorded timers: a passed ready time stops meaning "still unused" after this long without a new record. Same as character sections, because a timer is recorded by an import.</summary>
    public static readonly TimeSpan RecordedTimer = TimeSpan.FromDays(CharacterSectionDays);

    /// <summary>
    /// A mailbox is trusted for less time than other sections: mail may have been collected, and returned items or new mail
    /// change the earliest expiry. Intentionally shorter than <see cref="CharacterSectionDays"/>.
    /// </summary>
    public static readonly TimeSpan Mailbox = TimeSpan.FromDays(3);

    /// <summary>Auction observations at or under this age are fresh: one missed provider update at an hourly to two-hourly cadence.</summary>
    public static readonly TimeSpan MarketFresh = TimeSpan.FromHours(4);

    /// <summary>Auction observations older than this are stale and should not drive a decision. The sell advisor and deals scan default to <see cref="MarketFresh"/> through their own settings.</summary>
    public static readonly TimeSpan MarketStale = TimeSpan.FromHours(24);

    /// <summary>
    /// A lockout count that was not saved by the game is only shown as current for a day: unsaved instance entries age out
    /// quickly. Intentionally shorter than <see cref="RecordedTimer"/>.
    /// </summary>
    public static readonly TimeSpan UnsavedLockout = TimeSpan.FromHours(24);
}
