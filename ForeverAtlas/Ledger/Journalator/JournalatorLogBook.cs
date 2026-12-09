using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Ledger.Journalator;

public enum JournalatorRowKind
{
    AuctionSale = 0,
    AuctionPurchase = 1,
    AuctionExpired = 2,
    AuctionCancelled = 3,
    AuctionPosted = 4,
    VendorSale = 5,
    VendorPurchase = 6
}

/// <summary>A dated log row, not a trade fill or a current listing. A posting bid and buyout are asks, not cash.</summary>
public sealed record JournalatorLogRow(
    Guid Key, JournalatorRowKind Kind, DateTimeOffset At, string? ItemName, int? ItemId, int? Quantity,
    long? GrossCopper = null, long? DepositCopper = null, long? CutCopper = null, long? BidCopper = null, long? BuyoutCopper = null)
{
    internal long? SignedCopper => Kind switch
    {
        JournalatorRowKind.AuctionSale => GrossCopper + DepositCopper - CutCopper,
        JournalatorRowKind.VendorSale => GrossCopper,
        JournalatorRowKind.AuctionPurchase or JournalatorRowKind.VendorPurchase => -GrossCopper,
        _ => null
    };
}

public sealed record JournalatorCharacterLog(string SourceCharacterKey, CharacterId CharacterId, string Source, JournalatorLogRow[] Rows);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("journalator-auction-log-imported")]
public record JournalatorAuctionLogImported(string Source, string SourceCharacterKey, CharacterId CharacterId, JournalatorLogRow[] Rows);

/// <summary>Workspace-scoped decision state and Ledger evidence. The source character key is opaque.</summary>
[ReadModel]
public record JournalatorLogBook(WorkspaceId Id, JournalatorCharacterLog[] Logs)
{
    public static JournalatorLogBook Reduce(JournalatorAuctionLogImported imported, JournalatorLogBook? current, EventContext context)
    {
        current ??= new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), []);
        var prior = current.Logs.FirstOrDefault(log => log.SourceCharacterKey == imported.SourceCharacterKey);
        if (prior is null)
        {
            return current with { Logs = [.. current.Logs, new(imported.SourceCharacterKey, imported.CharacterId, imported.Source, imported.Rows)] };
        }

        var added = prior with { Rows = [.. prior.Rows.Concat(imported.Rows).DistinctBy(row => row.Key)] };
        return current with { Logs = [.. current.Logs.Select(log => log.SourceCharacterKey == added.SourceCharacterKey ? added : log)] };
    }

    public static JournalatorLogBook? Reduce(WorkspaceDeleted deleted, JournalatorLogBook? current) => null;
}
