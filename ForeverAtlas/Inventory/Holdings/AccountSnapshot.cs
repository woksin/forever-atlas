using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Reservations.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Holdings;

/// <summary>
/// One holding: a quantity of an item one character has in one location. Sections are disjoint, so an item
/// is counted once, where it was observed. Only bags and bank are usable stock; equipped copies, mail not yet
/// collected and items in an own auction listing are held apart and never enter transferable or workshop stock.
/// An auction listing holding is one listing; its buyout (for the whole listing) and expiry are null when unknown.
/// </summary>
public record Holding(
    CharacterId CharacterId,
    string CharacterName,
    string? Faction,
    int ItemId,
    string Location,
    long Quantity,
    int Stacks,
    string Knowledge,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    long? BuyoutCopper = null,
    DateTimeOffset? ExpiresAt = null)
{
    // The one rule used by the transfer planner, direct transfers, workshop stock and totals. Mail is not yet
    // collected (it must be taken from the mailbox first) and a listed item is not in the character's hands.
    public bool IsTransferable => Location is InventoryLocation.Bags or InventoryLocation.Bank;
}

/// <summary>
/// The observed state of a workspace at one moment, as the planning queries of Inventory, Professions and Workshop read it.
/// </summary>
public record AccountSnapshot(
    IReadOnlyList<CharacterDetail> Characters,
    IReadOnlyList<ItemReserve> Reserves,
    IReadOnlyList<Holding> Holdings,
    DateTimeOffset Now)
{
    public bool IsDemo => Characters.Any(character => character.IsDemo);

    public static async Task<AccountSnapshot> Load(WorkspaceId workspaceId, IReadModels readModels, TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        var characters = await readModels.Current<CharacterDetail>(character => character.WorkspaceId == workspaceId);
        var reserves = await readModels.Current<ItemReserve>(reserve => reserve.WorkspaceId == workspaceId);
        var ordered = characters.OrderBy(character => character.Name.Value, StringComparer.Ordinal).ToArray();
        return new(ordered, reserves, [.. ordered.SelectMany(character => HoldingsOf(character, now))], now);
    }

    public int ReserveFor(int itemId) => Reserves.FirstOrDefault(reserve => reserve.ItemId == itemId)?.Quantity ?? 0;

    /// <summary>
    /// Transferable quantity per item across the workspace: bags and bank, known or stale, before reserves. Mail and auction listings are excluded.
    /// </summary>
    public IReadOnlyDictionary<int, long> TransferableTotals() => Holdings
        .Where(holding => holding.IsTransferable)
        .GroupBy(holding => holding.ItemId)
        .ToDictionary(group => group.Key, group => group.Sum(holding => holding.Quantity));

    static IEnumerable<Holding> HoldingsOf(CharacterDetail character, DateTimeOffset now) =>
    [
        .. FromSection(character, InventoryLocation.Bags, character.Bags, now),
        .. FromSection(character, InventoryLocation.Bank, character.Bank, now),
        .. FromSection(character, InventoryLocation.Mail, character.Mail, now),
        .. FromAuctions(character, now),
        .. FromEquipment(character, now)
    ];

    static IEnumerable<Holding> FromAuctions(CharacterDetail character, DateTimeOffset now)
    {
        if (character.Auctions is not { Listings: not null } auctions || auctions.Completeness == SectionCompleteness.Unknown)
        {
            return [];
        }

        var knowledge = Knowledge.Of(auctions.Completeness, auctions.ObservedAt, now);
        return auctions.Listings
            .Where(listing => listing.Quantity > 0)
            .OrderBy(listing => listing.ItemId)
            .ThenBy(listing => listing.AuctionId)
            .Select(listing => new Holding(character.Id, character.Name.Value, character.Faction, listing.ItemId,
                InventoryLocation.AuctionListing, listing.Quantity, 1, knowledge, auctions.Completeness, auctions.ObservedAt,
                listing.BuyoutCopper, listing.ExpiresAt));
    }

    static IEnumerable<Holding> FromSection(CharacterDetail character, string location, InventorySection? section, DateTimeOffset now)
    {
        if (section?.Items is null || section.Completeness == SectionCompleteness.Unknown)
        {
            return [];
        }

        var knowledge = Knowledge.Of(section.Completeness, section.ObservedAt, now);
        return section.Items
            .Where(item => item.Quantity > 0)
            .GroupBy(item => item.ItemId)
            .OrderBy(group => group.Key)
            .Select(group => new Holding(character.Id, character.Name.Value, character.Faction, group.Key, location,
                group.Sum(item => (long)item.Quantity), group.Count(), knowledge, section.Completeness, section.ObservedAt));
    }

    static IEnumerable<Holding> FromEquipment(CharacterDetail character, DateTimeOffset now)
    {
        if (character.Equipment is not { } equipment || equipment.Completeness == SectionCompleteness.Unknown)
        {
            return [];
        }

        var knowledge = Knowledge.Of(equipment.Completeness, equipment.ObservedAt, now);
        return equipment.Slots
            .GroupBy(slot => slot.ItemId)
            .OrderBy(group => group.Key)
            .Select(group => new Holding(character.Id, character.Name.Value, character.Faction, group.Key, InventoryLocation.Equipped,
                group.Count(), group.Count(), knowledge, equipment.Completeness, equipment.ObservedAt));
    }
}
