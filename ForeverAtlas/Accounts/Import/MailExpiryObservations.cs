namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// Limits of the per-mail expiry rows of the <c>mail</c> section.
/// </summary>
public static class MailExpiry
{
    public const int MaximumRows = 100;
}

/// <summary>
/// One inbox row that carries attachments or money, or a single BagSync attachment when the mail it belongs to
/// is unknown. A null <paramref name="ExpiresAt" /> means no readable expiry. Amounts are the character's own
/// copper. The sender, subject and body are never part of the row.
/// </summary>
public record ObservedMailExpiry(DateTimeOffset? ExpiresAt, int Attachments, long? MoneyCopper, bool CashOnDelivery, long? CodCopper);

[EventType("mail-expiries-observed")]
public record MailExpiriesObserved(
    ImportBatchId ImportBatchId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedMailExpiry> Mails,
    string? Source = null);
