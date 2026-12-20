using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Gear.Targets.ReadingBoard;

[ReadModel]
public record GearTargetRow(
    WorkspaceId WorkspaceId, CharacterId CharacterId, int Slot, int ItemId, string Status,
    int? EquippedItemId, bool SlotRead, DateTimeOffset? EquipmentObservedAt,
    GearTargetHolding[] Holdings, GearTargetAsk? Ask)
{
    public int? Rank { get; init; }
    public GearTargetHorizon? Horizon { get; init; }
    public GearTargetSourceNote? SourceNote { get; init; }
    public GearTargetGuideLink? GuideLink { get; init; }

    public static ISubject<IEnumerable<GearTargetRow>> GearTargetsForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
            rm.Observe<GearTargetList>(list => list.Id == workspaceId),
            LinkedObservations.Observe(workspaceId, rm),
            (lists, roster) => ObserveBoard(workspaceId, characterId, lists.FirstOrDefault(), roster.ToArray(), rm, clock))
            .Switch().AsLiveQuery();

    static IObservable<IEnumerable<GearTargetRow>> ObserveBoard(
        WorkspaceId workspaceId, CharacterId characterId, GearTargetList? list, CharacterDetail[] roster, IReadModels rm, TimeProvider clock)
    {
        var targets = (list?.Targets ?? []).Where(target => target.CharacterId == characterId).ToArray();
        var character = roster.FirstOrDefault(character => character.Id == characterId);
        if (character is null || targets.Length == 0)
            return Observable.Return<IEnumerable<GearTargetRow>>([]);

        var itemIds = targets.Select(target => target.ItemId).Distinct().ToArray();
        var market = OwnAuction.MarketOf(character);
        IObservable<IEnumerable<ItemSourceObservations>> prices = market is null
            ? Observable.Return<IEnumerable<ItemSourceObservations>>([])
            : rm.Observe<ItemSourceObservations>(row => row.MarketKey == market && itemIds.Contains(row.ItemId));

        return Observable.CombineLatest(prices, Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (rows, _) => Build(workspaceId, character, roster, targets, rows, clock.GetUtcNow()));
    }

    static IEnumerable<GearTargetRow> Build(
        WorkspaceId workspaceId, CharacterDetail character, CharacterDetail[] roster, GearTarget[] targets,
        IEnumerable<ItemSourceObservations> prices, DateTimeOffset now)
    {
        var holdings = new GearTargetHoldings(roster, targets.Select(target => target.ItemId).ToHashSet(), now);
        var asks = prices.ToDictionary(row => row.ItemId, row => GearTargetAsk.From(row.Sources, character.IsDemo, now));
        var equipment = character.Equipment is { Completeness: not SectionCompleteness.Unknown } known ? known : null;
        return [.. targets.OrderBy(target => target.Slot).ThenBy(target => target.Rank ?? int.MaxValue).ThenBy(target => target.ItemId).Select(target =>
        {
            var equipped = equipment?.Slots.FirstOrDefault(item => item.Slot == target.Slot);
            var slotRead = equipped is not null || equipment?.EmptySlots?.Contains(target.Slot) == true;
            return new GearTargetRow(workspaceId, character.Id, target.Slot, target.ItemId, holdings.StatusOf(target.ItemId),
                equipped?.ItemId, slotRead, equipment?.ObservedAt, holdings.For(target.ItemId), asks.GetValueOrDefault(target.ItemId))
            {
                Rank = target.Rank,
                Horizon = target.Horizon,
                SourceNote = target.SourceNote,
                GuideLink = target.GuideLink,
            };
        })];
    }
}
