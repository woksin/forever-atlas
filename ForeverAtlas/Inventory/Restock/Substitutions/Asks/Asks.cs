using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Staleness;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Restock.Substitutions.Asks;

/// <summary>An observed ask for one unit (one use), not the amount paid or a guarantee of market depth.</summary>
[ReadModel]
public record ConsumableAsk(int ItemId, long Copper, string Source, string Market, DateTimeOffset ObservedAt)
{
    public static ISubject<IEnumerable<ConsumableAsk>> ReplacementAsksForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models, TimeProvider clock, IItemPriceLookup lookup) =>
        Observable.CombineLatest(
            models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted),
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.Id == characterId && row.RetiredAt == null),
            ConsumableGroupBook.Observe(workspaceId, models),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (workspaces, characters, groups, _) => (workspace: workspaces.FirstOrDefault(), character: characters.FirstOrDefault(), groups))
        .Select(input => Observable.FromAsync(() => Read(input.workspace, input.character, input.groups, lookup, clock.GetUtcNow())))
        .Switch().AsLiveQuery();

    static async Task<IEnumerable<ConsumableAsk>> Read(WorkspaceContents? workspace, CharacterDetail? character,
        ConsumableGroup[] groups, IItemPriceLookup lookup, DateTimeOffset now)
    {
        if (groups.Length == 0 || workspace is null || ObservedMarket(workspace, character) is not { } market) return [];

        int[] itemIds = [.. groups.SelectMany(group => group.ItemIds)];
        var quotes = await lookup.GetQuotes(market.Value, itemIds, workspace.Id);
        var asks = new List<ConsumableAsk>();
        foreach (var item in itemIds)
        {
            if (UsableAsk(quotes.GetValueOrDefault(item), market, now) is { } ask) asks.Add(ask);
        }
        return [.. asks.OrderBy(ask => ask.Copper).ThenByDescending(ask => ask.ObservedAt).ThenBy(ask => ask.ItemId)];
    }

    static MarketKey? ObservedMarket(WorkspaceContents workspace, CharacterDetail? character)
    {
        if (workspace.IsDemo || character is not { IsDemo: false, ConflictingRuleset: null }) return null;
        return WorkspaceContents.OwnsCharacter(workspace, character.Id) ? OwnAuction.MarketOf(character) : null;
    }

    static ConsumableAsk? UsableAsk(ItemPriceQuote? quote, MarketKey market, DateTimeOffset now)
    {
        if (quote is not { IsFixture: false, AskCopper: > 0 and <= VendorFloorQuote.MaxSafeCopper, ObservedAt: { } at }) return null;
        if (at > now || now - at > StalenessLimits.MarketStale || string.IsNullOrWhiteSpace(quote.Source)) return null;
        return new(quote.ItemId, quote.AskCopper.Value, quote.Source, market.Value, at);
    }
}
