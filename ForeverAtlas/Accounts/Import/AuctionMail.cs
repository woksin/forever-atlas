using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

public enum AuctionMailKind
{
    Sale = 0,
    Purchase = 1,
    Expired = 2,
    Cancelled = 3
}

/// <summary>
/// The addon's identifier of one auction house mail. It is built from observed fields, never from a player name.
/// </summary>
public record AuctionMailRecordKey(string Value) : ConceptAs<string>(Value)
{
    public const int MaxLength = 128;

    public static implicit operator AuctionMailRecordKey(string value) => new(value);
}

/// <summary>
/// One auction house mail of a character. The same mail read in a later import gives the same identifier,
/// so an outcome is recorded once.
/// </summary>
public record AuctionMailRecordId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly AuctionMailRecordId NotSet = new(Guid.Empty);

    public static AuctionMailRecordId For(WorkspaceId workspaceId, CharacterId characterId, AuctionMailRecordKey key) =>
        new(ObservationIdentifier.For("auction-mail", workspaceId, characterId.Value.ToString("N"), key.Value));

    public static implicit operator AuctionMailRecordId(Guid value) => new(value);
}

/// <summary>
/// Auction house invoices and unsold returns the addon has seen in the mailbox. It is a log, not the inbox: it is never complete.
/// </summary>
public record ExportedAuctionMail(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedAuctionMailRecord>? Records)
{
    public const int CurrentVersion = 2;
    public const int MaximumRecords = 100;

    public int Version { get; init; } = 1;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ObservedAuctionReturn[]? Returns { get; init; }
}

/// <summary>
/// One invoice. The bid is the sale or purchase price. A sale carries the returned deposit and the auction house cut;
/// a purchase has neither. A pending sale is a notice that the money has not arrived yet.
/// </summary>
public record ObservedAuctionMailRecord(
    string RecordId,
    [property: JsonConverter(typeof(JsonStringEnumConverter<AuctionMailKind>))] AuctionMailKind Kind,
    bool IsPending,
    string? ItemName,
    int? ItemId,
    int? Quantity,
    long BidCopper,
    long? BuyoutCopper,
    long? DepositCopper,
    long? FeeCopper,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset? ExpiresAt)
{
    const long MaximumCopper = 9007199254740991;

    /// <summary>The money the sale mail delivers: price plus returned deposit minus the cut. Null for a purchase.</summary>
    public long? NetProceedsCopper() => Kind == AuctionMailKind.Sale && DepositCopper is { } deposit && FeeCopper is { } fee
        ? BidCopper + deposit - fee
        : null;

    public bool IsValid() => HasIdentity() && HasValidItem() && HasValidAmounts();

    bool HasIdentity() => !string.IsNullOrWhiteSpace(RecordId) && RecordId.Length <= AuctionMailRecordKey.MaxLength
        && Kind is AuctionMailKind.Sale or AuctionMailKind.Purchase;

    bool HasValidItem() => ItemName is null or { Length: <= 128 } && ItemId is null or > 0 && Quantity is null or > 0;

    bool HasValidAmounts() =>
        BidCopper is > 0 and <= MaximumCopper && BuyoutCopper is null or (> 0 and <= MaximumCopper) &&
        (Kind == AuctionMailKind.Sale
            ? DepositCopper is >= 0 and <= MaximumCopper && FeeCopper is >= 0 and <= MaximumCopper && NetProceedsCopper() > 0
            : !IsPending && DepositCopper is null && FeeCopper is null);
}

/// <summary>One returned attachment from an expired or cancelled auction. No money is inferred.</summary>
public record ObservedAuctionReturn(
    string RecordId,
    [property: JsonConverter(typeof(JsonStringEnumConverter<AuctionMailKind>))] AuctionMailKind Kind,
    string? ItemName,
    int? ItemId,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset ExpiresAt,
    int? Quantity = null)
{
    public bool IsValid() => !string.IsNullOrWhiteSpace(RecordId) && RecordId.Length <= AuctionMailRecordKey.MaxLength &&
        Kind is AuctionMailKind.Expired or AuctionMailKind.Cancelled &&
        Quantity is null or > 0 && ItemId is null or > 0 && (ItemId is not null || !string.IsNullOrWhiteSpace(ItemName)) &&
        (ItemName is null || (ItemName.Length <= 128 && !ItemName.Any(character => char.IsControl(character) || character == '|'))) &&
        FirstSeenAt > DateTimeOffset.UnixEpoch && ExpiresAt >= FirstSeenAt;
}

/// <summary>
/// A sale of the character's own auction, seen as an invoice in the mailbox. Net is what the mail delivers.
/// While pending, the money had not arrived when the mail was read and nothing is realized.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("personal-auction-sale-observed")]
public record PersonalAuctionSaleObserved(
    WorkspaceId WorkspaceId,
    ImportBatchId ImportBatchId,
    CharacterId CharacterId,
    AuctionMailRecordKey RecordKey,
    string? ItemName,
    int? ItemId,
    int? Quantity,
    Copper Gross,
    Copper Deposit,
    Copper Fee,
    Copper Net,
    bool IsPending,
    DateTimeOffset ObservedAt,
    DateTimeOffset? MailExpiresAt,
    bool IsDemo);

/// <summary>
/// An auction the character won or bought out, seen as an invoice in the mailbox. The cost is the price paid.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("personal-auction-purchase-observed")]
public record PersonalAuctionPurchaseObserved(
    WorkspaceId WorkspaceId,
    ImportBatchId ImportBatchId,
    CharacterId CharacterId,
    AuctionMailRecordKey RecordKey,
    string? ItemName,
    int? ItemId,
    int? Quantity,
    Copper Cost,
    DateTimeOffset ObservedAt,
    DateTimeOffset? MailExpiresAt,
    bool IsDemo);

/// <summary>An expired auction seen as returned mail, without a cash flow or a confirmed listing ID.</summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("personal-auction-expiry-observed")]
public record PersonalAuctionExpiryObserved(
    WorkspaceId WorkspaceId,
    ImportBatchId ImportBatchId,
    CharacterId CharacterId,
    AuctionMailRecordKey RecordKey,
    string? ItemName,
    int? ItemId,
    DateTimeOffset ObservedAt,
    DateTimeOffset MailExpiresAt,
    bool IsDemo,
    int? Quantity = null);

/// <summary>A cancelled auction seen as returned mail, without a cash flow or a confirmed listing ID.</summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("personal-auction-cancellation-observed")]
public record PersonalAuctionCancellationObserved(
    WorkspaceId WorkspaceId,
    ImportBatchId ImportBatchId,
    CharacterId CharacterId,
    AuctionMailRecordKey RecordKey,
    string? ItemName,
    int? ItemId,
    DateTimeOffset ObservedAt,
    DateTimeOffset MailExpiresAt,
    bool IsDemo,
    int? Quantity = null);
