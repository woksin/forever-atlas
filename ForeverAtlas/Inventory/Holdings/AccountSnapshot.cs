using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Inventory.Availability.Listing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Reservations.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Holdings;

/// <summary>
/// One holding: a quantity of an item one character has in one location. Sections are disjoint, so an item
/// is counted once, where it was observed. Bags and bank are usable stock; a fresh non-COD mailbox is
/// available to its own character by policy; equipped copies and items in an own auction listing are held apart and never enter stock.
/// An auction listing holding is one listing; its buyout (for the whole listing) and expiry are null when unknown.
/// </summary>
/// <param name="BoundQuantity">The part of the quantity observed as bound to the character (ADR 0128).</param>
/// <param name="UnboundQuantity">The part observed as not bound. What is in neither part has unknown binding.</param>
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
    DateTimeOffset? ExpiresAt = null,
    bool CashOnDelivery = false,
    long BoundQuantity = 0,
    long UnboundQuantity = 0,
    long? AuctionId = null)
{
    // Bags and bank are usable by their owner. Mail is not yet collected and a listed item is
    // not in the character's hands, so neither is ever a transfer source. What counts as available to the owner is
    // AccountSnapshot.IsAvailableStock, which adds fresh non-COD mail by policy (ADR 0027).
    public bool IsTransferable => Location is InventoryLocation.Bags or InventoryLocation.Bank;
    internal long TransferCandidateQuantity => IsTransferable ? Quantity - BoundQuantity : 0;
    internal HoldingBinding[]? BindingBreakdown { get; init; }
}

public record HoldingBinding(ItemBinding Kind, long Quantity);

/// <summary>
/// The observed state of a workspace at one moment, as the planning queries of Inventory, Professions and Workshop read it.
/// </summary>
public record AccountSnapshot(
    IReadOnlyList<CharacterDetail> Characters,
    IReadOnlyList<ItemReserve> Reserves,
    IReadOnlyList<Holding> Holdings,
    DateTimeOffset Now,
    AvailabilityPolicy? Policy = null)
{
    public bool IsDemo => Characters.Any(character => character.IsDemo);

    public static async Task<AccountSnapshot> Load(WorkspaceId workspaceId, IReadModels readModels, TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        var characters = await LinkedObservations.Current(workspaceId, readModels);
        var reserves = await readModels.Current<ItemReserve>(reserve => reserve.WorkspaceId == workspaceId);
        var policies = await readModels.Current<WorkspaceAvailabilityPolicy>(policy => policy.WorkspaceId == workspaceId);
        var mailRows = await readModels.Current<CharacterObservedMail>(mail => mail.WorkspaceId == workspaceId);
        return From(characters, reserves, policies, mailRows, now);
    }

    internal static AccountSnapshot From(
        IEnumerable<CharacterDetail> characters, IReadOnlyList<ItemReserve> reserves, IEnumerable<WorkspaceAvailabilityPolicy> policies,
        IEnumerable<CharacterObservedMail> mailRows, DateTimeOffset now)
    {
        // Attachments are not tied to mail rows, so one COD row keeps all of that character's mail out of stock.
        var cashOnDelivery = mailRows
            .Where(mail => mail.Mails.Any(row => row.CashOnDelivery || row.CodCopper is > 0))
            .Select(mail => mail.Id)
            .ToHashSet();
        var policy = policies.FirstOrDefault() is { } chosen
            ? new AvailabilityPolicy(chosen.CountMailAttachments, chosen.CountUnsoldListings)
            : AvailabilityPolicy.Default;
        var ordered = characters.OrderBy(character => character.Name.Value, StringComparer.Ordinal).ThenBy(character => character.Id.Value).ToArray();
        return new(ordered, reserves, [.. ordered.SelectMany(character => HoldingsOf(character, now, cashOnDelivery.Contains(character.Id)))], now, policy);
    }

    public AvailabilityPolicy EffectivePolicy => Policy ?? AvailabilityPolicy.Default;

    public int ReserveFor(int itemId) => Reserves.FirstOrDefault(reserve => reserve.ItemId == itemId)?.Quantity ?? 0;

    /// <summary>
    /// The one availability rule shared by Workshop, the transfer planner, the shopping list and Today (ADR 0027).
    /// Bags and bank count. A mail attachment counts only when the mail snapshot is known (fresh), not cash on
    /// delivery and the policy counts mail; it is available to the receiving character alone. Own auction listings
    /// and equipped copies never count.
    /// </summary>
    public bool IsAvailableStock(Holding holding) =>
        holding.IsTransferable ||
        (holding.Location == InventoryLocation.Mail && EffectivePolicy.CountMailAttachments &&
            holding.Knowledge == Knowledge.Known && !holding.CashOnDelivery);

    /// <summary>
    /// Whether the holding is a quantity the given character can use itself: its own available stock, mailbox included.
    /// Another character's mailbox is never available without a transfer step.
    /// </summary>
    public bool IsAvailableTo(Holding holding, CharacterId character) =>
        holding.CharacterId == character ? IsAvailableStock(holding) : holding.TransferCandidateQuantity > 0;

    public long AvailableTo(CharacterId character, int itemId) => Holdings
        .Where(holding => holding.CharacterId == character && holding.ItemId == itemId && IsAvailableStock(holding))
        .Sum(holding => holding.Quantity);

    /// <summary>
    /// Available quantity per item across the workspace (bags, bank and counted mailboxes, known or stale, before reserves).
    /// </summary>
    public IReadOnlyDictionary<int, long> AvailableTotals() => Holdings
        .Where(IsAvailableStock)
        .GroupBy(holding => holding.ItemId)
        .ToDictionary(group => group.Key, group => group.Sum(holding => holding.Quantity));

    /// <summary>
    /// Per-location quantities of one item, for one character or (null) the whole workspace.
    /// </summary>
    public StockBreakdown BreakdownOf(int itemId, CharacterId? character = null) =>
        BreakdownOf(Holdings.Where(holding => holding.ItemId == itemId && (character is null || holding.CharacterId == character)));

    /// <summary>
    /// The breakdown of holdings the caller already grouped, so a view of every item reads the holdings once instead of once per item.
    /// </summary>
    /// <param name="holdings">The holdings of one item.</param>
    /// <returns>Where that stock is.</returns>
    public StockBreakdown BreakdownOf(IEnumerable<Holding> holdings)
    {
        var held = holdings.ToArray();
        long Sum(Func<Holding, bool> where) => held.Where(where).Sum(holding => holding.Quantity);
        return new(
            Sum(holding => holding.Location == InventoryLocation.Bags),
            Sum(holding => holding.Location == InventoryLocation.Bank),
            Sum(holding => holding.Location == InventoryLocation.Mail && IsAvailableStock(holding)),
            Sum(holding => holding.Location == InventoryLocation.Mail && !IsAvailableStock(holding)),
            Sum(holding => holding.Location == InventoryLocation.AuctionListing),
            EffectivePolicy.CountUnsoldListings);
    }

    internal static IEnumerable<Holding> HoldingsOf(CharacterDetail character, DateTimeOffset now, bool cashOnDelivery) =>
    [
        .. FromSection(character, InventoryLocation.Bags, character.Bags, now),
        .. FromSection(character, InventoryLocation.Bank, character.Bank, now),
        .. FromSection(character, InventoryLocation.Mail, character.Mail, now, cashOnDelivery),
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
            .ThenBy(listing => listing.BuyoutCopper)
            .ThenBy(listing => listing.ExpiresAt)
            .ThenBy(listing => listing.Quantity)
            .Select(listing => new Holding(character.Id, character.Name.Value, character.Faction, listing.ItemId,
                InventoryLocation.AuctionListing, listing.Quantity, 1, knowledge, auctions.Completeness, auctions.ObservedAt,
                listing.BuyoutCopper, listing.ExpiresAt, AuctionId: listing.AuctionId));
    }

    static IEnumerable<Holding> FromSection(CharacterDetail character, string location, InventorySection? section, DateTimeOffset now, bool cashOnDelivery = false)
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
                group.Sum(item => (long)item.Quantity), group.Count(), knowledge, section.Completeness, section.ObservedAt,
                CashOnDelivery: cashOnDelivery,
                BoundQuantity: group.Where(item => item.Bound == true).Sum(item => (long)item.Quantity),
                UnboundQuantity: group.Where(item => item.Bound == false).Sum(item => (long)item.Quantity))
            {
                BindingBreakdown = [.. group.Where(item => item.Binding.HasValue).GroupBy(item => item.Binding!.Value)
                    .OrderBy(binding => binding.Key).Select(binding => new HoldingBinding(binding.Key, binding.Sum(item => (long)item.Quantity)))]
            });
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
