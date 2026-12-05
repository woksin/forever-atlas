namespace ForeverAtlas.Inventory.Holdings;

/// <summary>
/// What a workspace counts as available stock beyond bags and bank (ADR 0027). Mail attachments count for the
/// receiving character only, from a fresh snapshot and never when cash on delivery. Unsold own auction listings
/// are never available; when counted they are a separate recoverable quantity that no plan allocates.
/// </summary>
public record AvailabilityPolicy(bool CountMailAttachments, bool CountUnsoldListings)
{
    public static readonly AvailabilityPolicy Default = new(true, false);
}

/// <summary>
/// The location breakdown of one item. <see cref="Available" /> is the only part a plan may use.
/// </summary>
public record StockBreakdown(long Bags, long Bank, long Mailbox, long MailboxExcluded, long UnsoldListings, bool CountsListings)
{
    public long Available => Bags + Bank + Mailbox;

    /// <summary>Lower-confidence quantity that may come back from own listings; zero unless the workspace chose to count it.</summary>
    public long Recoverable => CountsListings ? UnsoldListings : 0;
}
