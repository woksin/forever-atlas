using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Workspaces;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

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
    IEnumerable<CurrencyRow> Currencies,
    int TotalRowCount,
    int Offset,
    bool HasHoldings,
    IEnumerable<InventoryItemOption> ObservedItems)
{
    internal const string MailGap = "Mail was not observed for this character: snapshots from before mail export, or a mailbox never opened. Its contents are unknown, not empty.";
    const string AuctionGap = "Own auction listings were not observed for this character. They are unknown, not none.";
    const string NeverObserved = "Never observed. Open it in game and export again.";

    public static async Task<InventoryOverview?> InventoryForWorkspace(
        WorkspaceId workspaceId, CharacterId? characterId, string? location, string? knowledge, string? term,
        string? view, int? itemId, bool? largestFirst, int offset, int limit, IReadModels rm, AccountSnapshots snapshots,
        string? orderBy = null, bool? descending = null)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet ||
            await rm.GetInstanceById<Workspace>(workspaceId.Value) is not { } workspace)
            return null;
        var snapshot = await snapshots.Read(workspaceId, rm);
        if (characterId is not null && !snapshot.Characters.Any(character => character.Id == characterId)) return null;
        var isDemo = workspace.IsDemo || snapshot.IsDemo;
        var wanted = (term ?? string.Empty).Trim();
        if (wanted.Length > 128) wanted = wanted[..128];
        var names = wanted.Length == 0 || isDemo ? new Dictionary<int, string>() : await ItemNames(workspaceId, rm);
        var filter = new Filters(characterId, location, knowledge, itemId, wanted, names);
        offset = Math.Max(0, offset);
        limit = Math.Clamp(limit, 1, 200);
        var empty = new InventoryOverview(isDemo, SyntheticCatalog.Version, [], [], [], [], 0, offset, snapshot.Holdings.Count != 0, []);

        if (itemId is not null)
        {
            var (totals, _) = TotalsOf(snapshot, filter.MatchesItem, 0, 1);
            return totals.Length == 0 ? null : HoldingsPage(empty with { Totals = totals }, snapshot, filter, limit, largestFirst == true);
        }
        return view switch
        {
            "summary" => AddSources(empty, snapshot, characterId, includeCurrency: true),
            "totals" => TotalsPage(empty, snapshot, filter, limit, orderBy, descending == true),
            "restock" => RestockPage(empty, snapshot, filter, limit),
            _ => HoldingsPage(empty, snapshot, filter, limit, largestFirst == true, orderBy, descending == true)
        };
    }

    static InventoryOverview HoldingsPage(InventoryOverview page, AccountSnapshot snapshot, Filters filter, int limit, bool largestFirst,
        string? orderBy = null, bool descending = false)
    {
        var matches = snapshot.Holdings.Where(filter.MatchesHolding);
        var count = matches.Count();
        var ordered = largestFirst ? matches.OrderByDescending(holding => holding.Quantity) : orderBy switch
        {
            "itemId" => Sort(matches, holding => holding.ItemId, descending),
            "character" => Sort(matches, holding => holding.CharacterName, descending, StringComparer.OrdinalIgnoreCase),
            "quantity" => Sort(matches, holding => holding.Quantity, descending),
            "observedAt" => descending
                ? matches.OrderByDescending(holding => holding.ObservedAt)
                : matches.OrderBy(holding => holding.ObservedAt is null).ThenBy(holding => holding.ObservedAt),
            _ => null
        };
        if (ordered is not null)
        {
            matches = ordered.ThenBy(holding => holding.CharacterId.Value).ThenBy(holding => holding.Location, StringComparer.Ordinal)
                .ThenBy(holding => holding.ItemId).ThenBy(holding => holding.AuctionId).ThenBy(holding => holding.BuyoutCopper)
                .ThenBy(holding => holding.ExpiresAt).ThenBy(holding => holding.Quantity);
        }
        var usedIn = new Dictionary<int, string[]>();
        page = page with
        {
            Rows = [.. matches.Skip(page.Offset).Take(limit).Select(holding => RowFrom(holding, snapshot.Now, usedIn))],
            TotalRowCount = count
        };
        return largestFirst ? AddSources(page, snapshot, filter.CharacterId, includeCurrency: false) : page;
    }

    static IOrderedEnumerable<T> Sort<T, TKey>(IEnumerable<T> rows, Func<T, TKey> key, bool descending, IComparer<TKey>? comparer = null) =>
        descending ? rows.OrderByDescending(key, comparer) : rows.OrderBy(key, comparer);

    static InventoryOverview TotalsPage(InventoryOverview page, AccountSnapshot snapshot, Filters filter, int limit, string? orderBy, bool descending)
    {
        var (totals, count) = TotalsOf(snapshot, filter.MatchesItem, page.Offset, limit, orderBy, descending);
        return page with { Totals = totals, TotalRowCount = count };
    }

    static InventoryOverview RestockPage(InventoryOverview page, AccountSnapshot snapshot, Filters filter, int limit)
    {
        var ids = snapshot.Holdings.Select(holding => holding.ItemId).Distinct().Where(filter.MatchesItem).Order().ToArray();
        return page with
        {
            ObservedItems = [.. ids.Skip(page.Offset).Take(limit).Select(id => new InventoryItemOption(id, SyntheticCatalog.ItemName(id)))],
            TotalRowCount = ids.Length
        };
    }

    static InventoryOverview AddSources(InventoryOverview page, AccountSnapshot snapshot, CharacterId? characterId, bool includeCurrency)
    {
        var distinctItems = snapshot.Holdings.Where(holding => characterId is null || holding.CharacterId == characterId)
            .GroupBy(holding => (holding.CharacterId, holding.Location)).ToDictionary(group => group.Key, group => group.Count());
        var characters = snapshot.Characters.Where(character => characterId is null || character.Id == characterId);
        return page with
        {
            Locations = [.. characters.SelectMany(character => LocationsOf(character, snapshot, distinctItems))],
            Currencies = includeCurrency ? [.. characters.Select(character => CurrencyOf(character, snapshot.Now))] : []
        };
    }

    sealed record Filters(CharacterId? CharacterId, string? Location, string? Knowledge, int? ItemId, string Term, Dictionary<int, string> Names)
    {
        public bool MatchesItem(int id) => IncludesItem(id) && MatchesText(id);

        public bool MatchesHolding(Holding holding) =>
            (CharacterId is null || holding.CharacterId == CharacterId) &&
            (Location is null || holding.Location == Location) &&
            (Knowledge is null || holding.Knowledge == Knowledge) && IncludesItem(holding.ItemId) &&
            (MatchesText(holding.ItemId) || Contains(holding.CharacterName, Term));

        bool IncludesItem(int id) => ItemId is null || id == ItemId;

        bool MatchesText(int id) => Term.Length == 0 || Contains(id.ToString(CultureInfo.InvariantCulture), Term) ||
            Contains(SyntheticCatalog.ItemName(id), Term) || Contains(Names.GetValueOrDefault(id), Term);
    }

    static bool Contains(string? value, string term) => value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true;

    static async Task<Dictionary<int, string>> ItemNames(WorkspaceId workspaceId, IReadModels models) =>
        (await models.Current<ItemInfo>(item => item.WorkspaceId == workspaceId))
            .GroupBy(item => item.Observation.ItemId)
            .ToDictionary(group => group.Key, group => group.MaxBy(item => item.Observation.ObservedAt)!.Observation.Name);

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
            holding.Knowledge, holding.Completeness, holding.ObservedAt, holding.TransferCandidateQuantity > 0, item?.VendorSellCopper,
            recipes,
            holding.BuyoutCopper, TimeLeftOf(holding, now), holding.BoundQuantity, holding.UnboundQuantity, holding.AuctionId, holding.BindingBreakdown);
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

    static (ItemTotal[] Page, int Count) TotalsOf(AccountSnapshot snapshot, Func<int, bool> matches, int offset, int limit,
        string? orderBy = null, bool descending = false)
    {
        // Guild bank references never enter AccountSnapshot.Holdings (and cannot affect reserves, restock, net worth or goals).
        // A total is only a lower bound while any bag or bank in the workspace is unknown or partial.
        var isLowerBound = snapshot.Characters.Any(character =>
            character.Bags?.Completeness is not SectionCompleteness.Complete ||
            character.Bank?.Completeness is not SectionCompleteness.Complete);
        var held = snapshot.Holdings.ToLookup(holding => holding.ItemId);
        var itemIds = held.Select(group => group.Key)
            .Union(snapshot.Reserves.Where(reserve => reserve.Quantity > 0 || reserve.Earmark.Length > 0).Select(reserve => reserve.ItemId))
            .Where(matches).Order().ToArray();
        var reserves = snapshot.Reserves.GroupBy(candidate => candidate.ItemId).ToDictionary(group => group.Key, group => group.First());
        ItemTotal Total(int itemId)
        {
            var inStorage = held[itemId].Where(holding => holding.IsTransferable).ToArray();
            var known = inStorage.Where(holding => holding.Knowledge == Knowledge.Known).Sum(holding => holding.Quantity);
            var stale = inStorage.Where(holding => holding.Knowledge == Knowledge.Stale).Sum(holding => holding.Quantity);
            var reserve = reserves.GetValueOrDefault(itemId);
            var reserved = reserve?.Quantity ?? 0;
            var breakdown = snapshot.BreakdownOf(held[itemId]);
            var available = known + stale + breakdown.Mailbox;
            return new ItemTotal(
                itemId, SyntheticCatalog.ItemName(itemId), known, stale,
                held[itemId].Where(holding => holding.Location == InventoryLocation.Equipped).Sum(holding => holding.Quantity),
                inStorage.Sum(holding => holding.TransferCandidateQuantity), reserved, reserve?.Earmark ?? string.Empty,
                Math.Max(0, available - reserved), Math.Max(0, reserved - available), isLowerBound,
                held[itemId].Select(holding => holding.CharacterId).Distinct().Count(),
                held[itemId].Where(holding => holding.Location == InventoryLocation.Mail).Sum(holding => holding.Quantity),
                held[itemId].Where(holding => holding.Location == InventoryLocation.AuctionListing).Sum(holding => holding.Quantity),
                breakdown.Mailbox, breakdown.Recoverable);
        }
        var page = orderBy switch
        {
            "known" => Sort(itemIds.Select(Total), total => total.KnownQuantity, descending),
            "available" => Sort(itemIds.Select(Total), total => total.AvailableAfterReserve, descending),
            "holders" => Sort(itemIds.Select(Total), total => total.HolderCount, descending),
            _ => null,
        };
        return (page is null ? [.. itemIds.Skip(offset).Take(limit).Select(Total)] : [.. page.ThenBy(total => total.ItemId).Skip(offset).Take(limit)], itemIds.Length);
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
    long UnboundQuantity = 0,
    long? AuctionId = null,
    HoldingBinding[]? BindingBreakdown = null);

public record InventoryItemOption(int ItemId, string? Name);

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
