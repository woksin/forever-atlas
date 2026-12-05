using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Holdings.Search;

/// <summary>
/// The unified inventory of a workspace: one row per character, location and item, account totals against
/// reserves, and the observation state of every location, including the ones never observed.
/// </summary>
[ReadModel]
public record InventoryOverview(
    bool IsDemo,
    string CatalogVersion,
    IEnumerable<InventoryRow> Rows,
    IEnumerable<ItemTotal> Totals,
    IEnumerable<LocationStatus> Locations,
    IEnumerable<CurrencyRow> Currencies)
{
    const string MailGap = "Mail was not observed for this character: snapshots from before mail export, or a mailbox never opened. Its contents are unknown, not empty.";
    const string AuctionGap = "Own auction listings were not observed for this character. They are unknown, not none.";
    const string NeverObserved = "Never observed. Open it in game and export again.";

    public static async Task<InventoryOverview> InventoryForWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock)
    {
        var snapshot = await AccountSnapshot.Load(workspaceId, rm, clock);
        // Looked up once per item or character and location, not once per row: a large workspace has hundreds of
        // thousands of holdings, and a scan per row or per total is quadratic (B-390).
        var usedIn = new Dictionary<int, string[]>();
        var rows = snapshot.Holdings.Select(holding => RowFrom(holding, snapshot.Now, usedIn)).ToArray();
        var distinctItems = snapshot.Holdings.GroupBy(holding => (holding.CharacterId, holding.Location))
            .ToDictionary(group => group.Key, group => group.Count());
        return new(
            snapshot.IsDemo,
            SyntheticCatalog.Version,
            rows,
            TotalsOf(snapshot),
            [.. snapshot.Characters.SelectMany(character => LocationsOf(character, snapshot, distinctItems))],
            [.. snapshot.Characters.Select(character => CurrencyOf(character, snapshot.Now))]);
    }

    static InventoryRow RowFrom(Holding holding, DateTimeOffset now, Dictionary<int, string[]> usedIn)
    {
        var item = SyntheticCatalog.Item(holding.ItemId);
        if (!usedIn.TryGetValue(holding.ItemId, out var recipes))
        {
            recipes = [.. SyntheticCatalog.RecipesUsing(holding.ItemId).Select(recipe => recipe.Name)];
            usedIn[holding.ItemId] = recipes;
        }

        return new(
            holding.CharacterId, holding.CharacterName, holding.ItemId, item?.Name, holding.Location, holding.Quantity, holding.Stacks,
            holding.Knowledge, holding.Completeness, holding.ObservedAt, holding.IsTransferable, item?.VendorSellCopper,
            recipes,
            holding.BuyoutCopper, TimeLeftOf(holding, now), holding.BoundQuantity, holding.UnboundQuantity);
    }

    // The auction house buckets: short under 30 minutes, medium under 2 hours, long under 12 hours, otherwise very long.
    // An expiry already passed says only that the listing is over; whether it sold or expired is not observed.
    static string? TimeLeftOf(Holding holding, DateTimeOffset now)
    {
        if (holding.ExpiresAt is not { } expiresAt) return null;
        var left = expiresAt - now;
        return left <= TimeSpan.Zero ? "ended" :
            left < TimeSpan.FromMinutes(30) ? "short" :
            left < TimeSpan.FromHours(2) ? "medium" :
            left < TimeSpan.FromHours(12) ? "long" : "veryLong";
    }

    static ItemTotal[] TotalsOf(AccountSnapshot snapshot)
    {
        // Guild bank references never enter AccountSnapshot.Holdings (and cannot affect reserves, restock, net worth or goals).
        // A total is only a lower bound while any bag or bank in the workspace is unknown or partial.
        var isLowerBound = snapshot.Characters.Any(character =>
            character.Bags?.Completeness is not SectionCompleteness.Complete ||
            character.Bank?.Completeness is not SectionCompleteness.Complete);
        var held = snapshot.Holdings.ToLookup(holding => holding.ItemId);
        var itemIds = held.Select(group => group.Key)
            .Union(snapshot.Reserves.Where(reserve => reserve.Quantity > 0 || reserve.Earmark.Length > 0).Select(reserve => reserve.ItemId))
            .Order();
        var reserves = snapshot.Reserves.GroupBy(candidate => candidate.ItemId).ToDictionary(group => group.Key, group => group.First());
        return [.. itemIds.Select(itemId =>
        {
            var transferable = held[itemId].Where(holding => holding.IsTransferable).ToArray();
            var known = transferable.Where(holding => holding.Knowledge == Knowledge.Known).Sum(holding => holding.Quantity);
            var stale = transferable.Where(holding => holding.Knowledge == Knowledge.Stale).Sum(holding => holding.Quantity);
            var reserve = reserves.GetValueOrDefault(itemId);
            var reserved = reserve?.Quantity ?? 0;
            var breakdown = snapshot.BreakdownOf(held[itemId]);
            var available = known + stale + breakdown.Mailbox;
            return new ItemTotal(
                itemId, SyntheticCatalog.ItemName(itemId), known, stale,
                held[itemId].Where(holding => holding.Location == InventoryLocation.Equipped).Sum(holding => holding.Quantity),
                known + stale, reserved, reserve?.Earmark ?? string.Empty,
                Math.Max(0, available - reserved), Math.Max(0, reserved - available), isLowerBound,
                held[itemId].Select(holding => holding.CharacterId).Distinct().Count(),
                held[itemId].Where(holding => holding.Location == InventoryLocation.Mail).Sum(holding => holding.Quantity),
                held[itemId].Where(holding => holding.Location == InventoryLocation.AuctionListing).Sum(holding => holding.Quantity),
                breakdown.Mailbox, breakdown.Recoverable);
        })];
    }

    static IEnumerable<LocationStatus> LocationsOf(
        CharacterDetail character, AccountSnapshot snapshot, Dictionary<(CharacterId CharacterId, string Location), int> distinctItems)
    {
        yield return StatusOf(character, InventoryLocation.Bags, character.Bags?.Completeness, character.Bags?.ObservedAt, snapshot, distinctItems, character.Bags?.Source);
        yield return StatusOf(character, InventoryLocation.Bank, character.Bank?.Completeness, character.Bank?.ObservedAt, snapshot, distinctItems, character.Bank?.Source);
        yield return StatusOf(character, InventoryLocation.Equipped, character.Equipment?.Completeness, character.Equipment?.ObservedAt, snapshot, distinctItems);
        yield return StatusOf(character, InventoryLocation.Mail, character.Mail?.Completeness, character.Mail?.ObservedAt, snapshot, distinctItems, character.Mail?.Source);
        yield return StatusOf(character, InventoryLocation.AuctionListing, character.Auctions?.Completeness, character.Auctions?.ObservedAt, snapshot, distinctItems, character.Auctions?.Source);
    }

    static LocationStatus StatusOf(
        CharacterDetail character,
        string location,
        SectionCompleteness? completeness,
        DateTimeOffset? observedAt,
        AccountSnapshot snapshot,
        Dictionary<(CharacterId CharacterId, string Location), int> distinctItems,
        string? source = null)
    {
        var knowledge = Knowledge.Of(completeness, observedAt, snapshot.Now);
        var note = knowledge == Knowledge.Unknown ? location switch
            {
                InventoryLocation.Mail => MailGap,
                InventoryLocation.AuctionListing => AuctionGap,
                _ => NeverObserved
            } :
            completeness == SectionCompleteness.Partial ? "Partially observed: quantities are a lower bound." :
            knowledge == Knowledge.Stale ? $"Observed more than {Knowledge.StaleAfterDays} days ago." : string.Empty;
        return new(
            character.Id, character.Name.Value, location, completeness ?? SectionCompleteness.Unknown, observedAt, knowledge,
            distinctItems.GetValueOrDefault((character.Id, location)), note, source);
    }

    static CurrencyRow CurrencyOf(CharacterDetail character, DateTimeOffset now)
    {
        var currency = character.Currency;
        var named = currency?.Currencies?.Select(entry => new NamedCurrency(entry.CurrencyId, entry.Name, entry.Quantity)).ToArray() ?? [];
        var knowledge = currency?.Copper is null && named.Length == 0 ? Knowledge.Unknown : Knowledge.Of(currency!.Completeness, currency.ObservedAt, now);
        return new(
            character.Id, character.Name.Value, knowledge == Knowledge.Unknown ? null : currency?.Copper?.Value,
            currency?.Completeness ?? SectionCompleteness.Unknown, currency?.ObservedAt, knowledge, currency?.Source, knowledge == Knowledge.Unknown ? [] : named);
    }
}

public record InventoryRow(
    CharacterId CharacterId,
    string CharacterName,
    int ItemId,
    string? ItemName,
    string Location,
    long Quantity,
    int Stacks,
    string Knowledge,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    bool IsTransferable,
    long? VendorSellCopper,
    IEnumerable<string> UsedInRecipes,
    long? BuyoutCopper = null,
    string? TimeLeft = null,
    long BoundQuantity = 0,
    long UnboundQuantity = 0);

/// <summary>
/// Account-wide quantity of one item. Equipped copies, mail and items in own auction listings are reported apart and
/// are never transferable. <c>AvailableAfterReserve</c> follows the shared availability rule (ADR 0027): bags, bank and
/// counted mailbox attachments. Recoverable listings are a separate lower-confidence quantity, never part of it.
/// </summary>
public record ItemTotal(
    int ItemId,
    string? ItemName,
    long KnownQuantity,
    long StaleQuantity,
    long EquippedQuantity,
    long TransferableQuantity,
    int ReserveQuantity,
    string Earmark,
    long AvailableAfterReserve,
    long ReserveShortfall,
    bool IsLowerBound,
    int HolderCount,
    long MailQuantity = 0,
    long ListedQuantity = 0,
    long MailboxAvailableQuantity = 0,
    long RecoverableListingQuantity = 0);

public record LocationStatus(
    CharacterId CharacterId,
    string CharacterName,
    string Location,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    string Knowledge,
    int DistinctItems,
    string Note,
    string? Source = null);

public record CurrencyRow(
    CharacterId CharacterId,
    string CharacterName,
    long? Copper,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    string Knowledge,
    string? Source = null,
    IEnumerable<NamedCurrency>? Currencies = null);

/// <summary>A currency balance as the source gave it; the name is null when the source stores only the id.</summary>
public record NamedCurrency(int CurrencyId, string? Name, long Quantity);
