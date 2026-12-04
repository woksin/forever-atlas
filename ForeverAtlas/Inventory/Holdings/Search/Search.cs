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
    const string MailNote = "Mail is not part of the current addon export, so mailbox contents are unknown.";
    const string NeverObserved = "Never observed. Open it in game and export again.";

    public static async Task<InventoryOverview> InventoryForWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock)
    {
        var snapshot = await AccountSnapshot.Load(workspaceId, rm, clock);
        var rows = snapshot.Holdings.Select(RowFrom).ToArray();
        return new(
            snapshot.IsDemo,
            SyntheticCatalog.Version,
            rows,
            TotalsOf(snapshot),
            [.. snapshot.Characters.SelectMany(character => LocationsOf(character, snapshot))],
            [.. snapshot.Characters.Select(character => CurrencyOf(character, snapshot.Now))]);
    }

    static InventoryRow RowFrom(Holding holding)
    {
        var item = SyntheticCatalog.Item(holding.ItemId);
        return new(
            holding.CharacterId, holding.CharacterName, holding.ItemId, item?.Name, holding.Location, holding.Quantity, holding.Stacks,
            holding.Knowledge, holding.Completeness, holding.ObservedAt, holding.IsTransferable, item?.VendorSellCopper,
            [.. SyntheticCatalog.RecipesUsing(holding.ItemId).Select(recipe => recipe.Name)]);
    }

    static ItemTotal[] TotalsOf(AccountSnapshot snapshot)
    {
        // A total is only a lower bound while any bag or bank in the workspace is unknown or partial.
        var isLowerBound = snapshot.Characters.Any(character =>
            character.Bags?.Completeness is not SectionCompleteness.Complete ||
            character.Bank?.Completeness is not SectionCompleteness.Complete);
        var held = snapshot.Holdings.ToLookup(holding => holding.ItemId);
        var itemIds = held.Select(group => group.Key)
            .Union(snapshot.Reserves.Where(reserve => reserve.Quantity > 0 || reserve.Earmark.Length > 0).Select(reserve => reserve.ItemId))
            .Order();
        return [.. itemIds.Select(itemId =>
        {
            var transferable = held[itemId].Where(holding => holding.IsTransferable).ToArray();
            var known = transferable.Where(holding => holding.Knowledge == Knowledge.Known).Sum(holding => holding.Quantity);
            var stale = transferable.Where(holding => holding.Knowledge == Knowledge.Stale).Sum(holding => holding.Quantity);
            var reserve = snapshot.Reserves.FirstOrDefault(candidate => candidate.ItemId == itemId);
            var reserved = reserve?.Quantity ?? 0;
            return new ItemTotal(
                itemId, SyntheticCatalog.ItemName(itemId), known, stale,
                held[itemId].Where(holding => !holding.IsTransferable).Sum(holding => holding.Quantity),
                known + stale, reserved, reserve?.Earmark ?? string.Empty,
                Math.Max(0, known + stale - reserved), Math.Max(0, reserved - known - stale), isLowerBound,
                held[itemId].Select(holding => holding.CharacterId).Distinct().Count());
        })];
    }

    static IEnumerable<LocationStatus> LocationsOf(CharacterDetail character, AccountSnapshot snapshot)
    {
        yield return StatusOf(character, InventoryLocation.Bags, character.Bags?.Completeness, character.Bags?.ObservedAt, snapshot);
        yield return StatusOf(character, InventoryLocation.Bank, character.Bank?.Completeness, character.Bank?.ObservedAt, snapshot);
        yield return StatusOf(character, InventoryLocation.Equipped, character.Equipment?.Completeness, character.Equipment?.ObservedAt, snapshot);
        yield return new(character.Id, character.Name.Value, InventoryLocation.Mail, SectionCompleteness.Unknown, null, Knowledge.Unknown, 0, MailNote);
    }

    static LocationStatus StatusOf(
        CharacterDetail character,
        string location,
        SectionCompleteness? completeness,
        DateTimeOffset? observedAt,
        AccountSnapshot snapshot)
    {
        var knowledge = Knowledge.Of(completeness, observedAt, snapshot.Now);
        var note = knowledge == Knowledge.Unknown ? NeverObserved :
            completeness == SectionCompleteness.Partial ? "Partially observed: quantities are a lower bound." :
            knowledge == Knowledge.Stale ? $"Observed more than {Knowledge.StaleAfterDays} days ago." : string.Empty;
        return new(
            character.Id, character.Name.Value, location, completeness ?? SectionCompleteness.Unknown, observedAt, knowledge,
            snapshot.Holdings.Count(holding => holding.CharacterId == character.Id && holding.Location == location), note);
    }

    static CurrencyRow CurrencyOf(CharacterDetail character, DateTimeOffset now)
    {
        var currency = character.Currency;
        var knowledge = currency?.Copper is null ? Knowledge.Unknown : Knowledge.Of(currency.Completeness, currency.ObservedAt, now);
        return new(
            character.Id, character.Name.Value, knowledge == Knowledge.Unknown ? null : currency?.Copper?.Value,
            currency?.Completeness ?? SectionCompleteness.Unknown, currency?.ObservedAt, knowledge);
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
    IEnumerable<string> UsedInRecipes);

/// <summary>
/// Account-wide quantity of one item. Equipped copies are reported apart and never counted as transferable.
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
    int HolderCount);

public record LocationStatus(
    CharacterId CharacterId,
    string CharacterName,
    string Location,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    string Knowledge,
    int DistinctItems,
    string Note);

public record CurrencyRow(
    CharacterId CharacterId,
    string CharacterName,
    long? Copper,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    string Knowledge);
