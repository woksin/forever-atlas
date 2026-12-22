using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.GroupLoot.TradeWindows;

/// <summary>An estimated deadline on the currently selected bag snapshot; it does not grant trade eligibility.</summary>
[ReadModel]
public record AgendaTradeWindow(CharacterId CharacterId, string Location, ItemKey ItemId, string? ItemName, int Quantity,
    DateTimeOffset ReadAt, DateTimeOffset EstimatedEndsAt)
{
    // Group displays distinguish an expired observation from no observed window at all.
    public static ISubject<IEnumerable<AgendaTradeWindow>> TradeWindowsInWorkspace(
        WorkspaceId workspaceId, IReadModels models, TimeProvider clock, bool? includeExpired = null) =>
        Observable.CombineLatest(LinkedObservations.Observe(workspaceId, models), ItemInfo.ItemInfoInWorkspace(workspaceId, models),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (roster, catalog, _) => ObservedWindows(roster, catalog, clock.GetUtcNow(), includeExpired == true)).AsLiveQuery();

    static IEnumerable<AgendaTradeWindow> ObservedWindows(
        IEnumerable<CharacterDetail> roster, IEnumerable<ItemInfo> catalog, DateTimeOffset now, bool includeExpired)
    {
        var names = catalog.ToDictionary(row => row.Observation.ItemId, row => row.Observation.Name);
        return [.. roster.SelectMany(character => FromBags(character, names, now))
            .Where(window => includeExpired || window.EstimatedEndsAt > now).OrderBy(window => window.EstimatedEndsAt)];
    }

    static IEnumerable<AgendaTradeWindow> FromBags(CharacterDetail character, IReadOnlyDictionary<int, string> names, DateTimeOffset now)
    {
        if (character.Bags is not { Completeness: not SectionCompleteness.Unknown, Items: { } items, ObservedAt: { } at } || at > now) yield break;
        foreach (var stack in items)
        {
            if (stack.TradeWindow is not { } window || !window.IsValid(at)) continue;
            var endsAt = window.ReadAt.AddSeconds(window.RemainingSeconds);
            yield return new(character.Id, stack.Location, stack.ItemId, names.GetValueOrDefault(stack.ItemId), stack.Quantity, window.ReadAt, endsAt);
        }
    }
}
