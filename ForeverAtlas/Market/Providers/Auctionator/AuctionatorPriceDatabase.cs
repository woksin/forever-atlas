using System.Globalization;

namespace ForeverAtlas.Market.Providers.Auctionator;

/// <summary>
/// What the format detector recognized in one <c>AUCTIONATOR_PRICE_DATABASE</c> table. Nothing here is a statement about a market scope:
/// the keys are the addon's own, and only an explicit user mapping turns one into a <see cref="MarketScope"/>.
/// </summary>
/// <param name="DatabaseVersion">The addon's own version marker, when the file carries one.</param>
/// <param name="DayLayout">Which of the <see cref="AuctionatorDayLayouts"/> was seen.</param>
/// <param name="Markets">One entry per realm and faction key, readable or not.</param>
/// <param name="Warnings">What was ignored, in words for the person importing.</param>
public record AuctionatorPriceDatabase(
    long? DatabaseVersion,
    string DayLayout,
    IReadOnlyList<AuctionatorMarketTable> Markets,
    IReadOnlyList<string> Warnings)
{
    /// <summary>Schema label stored with every observation: the adapter's unverified version, the addon's marker and the day layout seen.</summary>
    public string SchemaVersion =>
        $"{AuctionatorScanProvider.SchemaVersion}/db-{DatabaseVersion?.ToString(CultureInfo.InvariantCulture) ?? "unknown"}/{DayLayout}";

    /// <summary>The newest day index anywhere in the file, or null when no entry carries one.</summary>
    public long? NewestScanDay => Markets.SelectMany(market => market.Rows).Max(row => row.ScanDay);
}

/// <summary>
/// The price entries under one realm and faction key.
/// </summary>
/// <param name="ProviderMarketKey">The key exactly as the addon wrote it.</param>
/// <param name="Rows">Entries with a numeric item key and a positive integer minimum buyout.</param>
/// <param name="SkippedItemKeys">Entries whose key is not a plain item id, such as item variants. They are not guessed at.</param>
/// <param name="InvalidRows">Entries with a plain item id but no usable minimum buyout, or an item id that appears twice.</param>
/// <param name="UnreadableReason">Why nothing can be imported from this key, or null when it is readable.</param>
public record AuctionatorMarketTable(
    string ProviderMarketKey,
    IReadOnlyList<AuctionatorPriceRow> Rows,
    int SkippedItemKeys,
    int InvalidRows,
    string? UnreadableReason)
{
    public bool IsReadable => UnreadableReason is null;
}

/// <summary>
/// One item's minimum buyout as the addon stored it. <paramref name="ScanDay"/> is the newest day index on the entry, or null when it has none.
/// </summary>
public record AuctionatorPriceRow(int ItemId, long MinBuyoutCopper, long? ScanDay);

/// <summary>
/// Where an entry keeps its day indexes. Part of the schema label, so a later verified adapter can tell the shapes apart.
/// </summary>
public static class AuctionatorDayLayouts
{
    /// <summary>No entry carries a day index.</summary>
    public const string None = "no-days";

    /// <summary>Day indexes are the keys of the <c>h</c>, <c>l</c> or <c>a</c> tables of an entry.</summary>
    public const string DayTables = "day-tables";

    /// <summary>Day indexes are entry keys of the form <c>d&lt;N&gt;</c>.</summary>
    public const string DayKeys = "day-keys";

    /// <summary>Both layouts appear in the same file.</summary>
    public const string Mixed = "mixed-days";
}

/// <summary>
/// Outcome of reading a file: either a recognized database or the reason it was rejected. Never both.
/// </summary>
public record AuctionatorReadResult(AuctionatorPriceDatabase? Database, string? Rejection)
{
    public static AuctionatorReadResult Rejected(string reason) => new(null, reason);
}
