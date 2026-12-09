using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.Search.Answer;

/// <summary>The evidence for one expanded search hit. This is computed on demand and is not stored.</summary>
[ReadModel]
public record ItemAnswer
{
    public required WorkspaceId WorkspaceId { get; init; }
    public required ItemKey ItemId { get; init; }
    public required MarketKey MarketKey { get; init; }
    public required ItemAnswerCharacter[] Characters { get; init; }
    public required ItemAnswerTransit[] Transit { get; init; }
    public ItemAnswerReserve? Reserve { get; init; }
    public bool HasSellKeepRule { get; init; }
    public required string[] WatchedMarkets { get; init; }
    public ItemAnswerAsk? Ask { get; init; }

    public static async Task<ItemAnswer?> WhereIsItem(
        WorkspaceId workspaceId, ItemKey itemId, MarketKey? marketKey, IReadModels models, AccountSnapshots snapshots,
        IEnumerable<IItemPriceLookup> priceLookups)
    {
        if (itemId is not { Value: > 0 } || workspaceId is null || workspaceId.Value == Guid.Empty) return null;
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace) return null;

        var snapshot = await snapshots.Read(workspaceId, models);
        var sets = await models.Current<CharacterGearSets>(row => row.WorkspaceId == workspaceId);
        var sent = await models.Current<CharacterOutgoingMail>(row => row.WorkspaceId == workspaceId);
        var watched = await models.Current<WatchlistEntry>(row => row.WorkspaceId == workspaceId && row.ItemId == itemId.Value);
        var sell = await SellPreferences.Load(workspaceId, models);
        var key = new MarketKey(marketKey?.Value.Trim() ?? string.Empty);
        return new()
        {
            WorkspaceId = workspaceId,
            ItemId = itemId,
            MarketKey = key,
            Characters = CharactersForItem(itemId, snapshot, sets),
            Transit = TransitForItem(itemId, snapshot, sent),
            Reserve = ReserveForItem(itemId, snapshot),
            HasSellKeepRule = sell.KeepItemIds.Contains(itemId.Value),
            WatchedMarkets = [.. watched.Select(row => row.MarketKey.Value).Distinct().Order(StringComparer.Ordinal)],
            Ask = await LatestAsk(itemId, key, workspace, priceLookups)
        };
    }

    static ItemAnswerCharacter[] CharactersForItem(ItemKey itemId, AccountSnapshot snapshot, IEnumerable<CharacterGearSets> sets)
    {
        var holdings = snapshot.Holdings.Where(holding => holding.ItemId == itemId.Value).ToLookup(holding => holding.CharacterId);
        var memberships = sets.SelectMany(row => row.Sets
                .Where(set => set.Slots.Any(slot => slot.ItemId == itemId.Value))
                .Select(set => (row.Id, Set: new ItemAnswerGearSet(set.Name, set.Source.ToString()))))
            .ToLookup(row => row.Id, row => row.Set);
        return [.. snapshot.Characters
            .Where(character => holdings.Contains(character.Id) || memberships.Contains(character.Id))
            .Select(character => new ItemAnswerCharacter(character.Id, character.Name.Value, character.ClientBuild?.Realm, character.IsDemo,
                Locations(holdings[character.Id]), [.. memberships[character.Id].Distinct()
                    .OrderBy(set => set.Source, StringComparer.Ordinal).ThenBy(set => set.Name, StringComparer.Ordinal)]))];
    }

    // A character has one snapshot per location, even when it contains several auction listings.
    static ItemAnswerLocation[] Locations(IEnumerable<Holding> holdings) =>
        [.. holdings.GroupBy(holding => holding.Location).Select(group =>
        {
            var evidence = group.First();
            return new ItemAnswerLocation(group.Key, group.Sum(holding => holding.Quantity),
                evidence.ObservedAt, evidence.Knowledge == Knowledge.Stale, evidence.Completeness);
        })];

    static ItemAnswerTransit[] TransitForItem(ItemKey itemId, AccountSnapshot snapshot, IEnumerable<CharacterOutgoingMail> logs)
    {
        var senders = snapshot.Characters.ToDictionary(character => character.Id);
        return [.. InTransitMailRules.Compose(logs, snapshot.Characters, snapshot.Now)
            .SelectMany(mail => mail.Items.Where(item => item.ItemId == itemId.Value).Select(item =>
                new ItemAnswerTransit(mail.RecordId, mail.SenderId, mail.SenderName, senders[mail.SenderId].ClientBuild?.Realm,
                    mail.RecipientName, mail.RecipientRealm, item.Quantity, mail.SentAt, senders[mail.SenderId].IsDemo)))];
    }

    static ItemAnswerReserve? ReserveForItem(ItemKey itemId, AccountSnapshot snapshot) =>
        snapshot.Reserves.FirstOrDefault(row => row.ItemId == itemId.Value && (row.Quantity > 0 || !string.IsNullOrWhiteSpace(row.Earmark))) is { } reserve
            ? new(reserve.Quantity, reserve.Earmark) : null;

    static async Task<ItemAnswerAsk?> LatestAsk(
        ItemKey itemId, MarketKey key, WorkspaceContents workspace, IEnumerable<IItemPriceLookup> priceLookups)
    {
        if (key.Value.Length == 0) return null;

        var quotes = await Task.WhenAll(priceLookups.Select(lookup => lookup.GetQuotes(key.Value, [itemId.Value], workspace.Id)));
        var latest = quotes.Select(result => result.GetValueOrDefault(itemId.Value))
            .Where(quote => quote is { AskCopper: not null } && (!quote.IsFixture || workspace.IsDemo))
            .MaxBy(quote => quote!.ObservedAt);
        return latest?.AskCopper is { } ask ? new(ask, latest.ObservedAt, latest.Source, latest.IsFixture) : null;
    }
}

public record ItemAnswerCharacter(
    CharacterId CharacterId, string Name, string? Realm, bool IsSample, ItemAnswerLocation[] Locations, ItemAnswerGearSet[] GearSets);

public record ItemAnswerLocation(string Location, long Quantity, DateTimeOffset? ObservedAt, bool IsStale, SectionCompleteness Completeness);

public record ItemAnswerGearSet(string Name, string Source);

public record ItemAnswerTransit(
    string RecordId, CharacterId SenderId, string Sender, string? SenderRealm, string Recipient, string? RecipientRealm,
    long Quantity, DateTimeOffset SentAt, bool IsSample);

public record ItemAnswerReserve(int Quantity, string Earmark);

public record ItemAnswerAsk(long UnitCopper, DateTimeOffset? ObservedAt, string Source, bool IsFixture);
