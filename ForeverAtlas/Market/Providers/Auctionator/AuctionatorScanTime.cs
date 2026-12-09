namespace ForeverAtlas.Market.Providers.Auctionator;

/// <summary>
/// Turns the addon's day index into an observation time, when that can be defended. The epoch is an assumption (see <see cref="AssumedDayZero"/>),
/// so it is used only when the newest day in the file agrees with the file's own modified time. Otherwise nothing is dated by day index.
/// </summary>
public static class AuctionatorScanTime
{
    /// <summary>
    /// Assumed start of day zero. Unverified: taken from recollection of the addon, not from its source, and the addon may count days in local time.
    /// </summary>
    public static readonly DateTimeOffset AssumedDayZero = new(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);

    // The file is written after the last scan, so the newest day cannot start more than a time zone's width after the file time.
    static readonly TimeSpan _aheadOfFile = TimeSpan.FromDays(1);

    // A newest scan further back than this is more likely a wrong epoch than a year without scanning.
    static readonly TimeSpan _behindFile = TimeSpan.FromDays(365);

    /// <summary>
    /// Whether day indexes in a file can be dated: the newest one must land at or shortly before the file's modified time under the assumed epoch.
    /// </summary>
    public static bool IsDeterminable(long? newestScanDay, DateTimeOffset fileTime) =>
        newestScanDay is { } day
        && StartOf(day) <= fileTime + _aheadOfFile
        && StartOf(day) >= fileTime - _behindFile;

    /// <summary>
    /// The observation time of one entry. A dated entry gets the start of its scan day, never later than the file time: day precision, about a day of uncertainty.
    /// An entry that cannot be dated gets the file time, which is the latest the scan can have happened, not when it happened.
    /// </summary>
    public static AuctionatorObservationTime Resolve(long? scanDay, bool scanDaysDeterminable, DateTimeOffset fileTime) =>
        scanDaysDeterminable && scanDay is { } day
            ? new(StartOf(day) < fileTime ? StartOf(day) : fileTime, true)
            : new(fileTime, false);

    static DateTimeOffset StartOf(long day) => AssumedDayZero.AddDays(day);
}

/// <summary>
/// When an entry was observed and whether that came from its scan day or is only the file time.
/// </summary>
public record AuctionatorObservationTime(DateTimeOffset ObservedAt, bool FromScanDay);
