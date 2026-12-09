using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// Limits of the per-mail expiry rows of the <c>mail</c> section.
/// </summary>
public static class MailExpiry
{
    public const int MaximumRows = 100;

    internal static bool ValidRows(IEnumerable<ObservedMailExpiry> rows) => rows.Take(MaximumRows + 1).Count() <= MaximumRows &&
        rows.All(row => row is { Attachments: >= 0 } && row.MoneyCopper is null or > 0 && row.CodCopper is null or > 0 && row.HasValidAttachedMoney());
}

/// <summary>
/// One inbox row that carries attachments or money, or a single BagSync attachment when the mail it belongs to
/// is unknown. A null <paramref name="ExpiresAt" /> means no readable expiry. Amounts are the character's own
/// copper. The sender, subject and body are never part of the row.
/// </summary>
public record ObservedMailExpiry(DateTimeOffset? ExpiresAt, int Attachments, long? MoneyCopper, bool CashOnDelivery, long? CodCopper,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? AttachedMoneyCopper = null)
{
    internal bool HasValidAttachedMoney() => AttachedMoneyCopper is null or 0 ||
        (AttachedMoneyCopper > 0 && !CashOnDelivery && CodCopper is null);
}

/// <summary>Inbox evidence can have a different date and source from its imported item list.</summary>
public record InboxObservationMetadata(
    DateTimeOffset? ObservedAt = null, SectionCompleteness? Completeness = null, string? Source = null,
    bool? AttachedMoneyComplete = null);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("mail-expiries-observed")]
public record MailExpiriesObserved(
    ImportBatchId ImportBatchId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedMailExpiry> Mails,
    string? Source = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? AttachedMoneyComplete = null);
