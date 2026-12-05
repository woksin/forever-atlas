using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Gear.GearSets.Listing;

/// <summary>
/// A character's imported gear sets, with each item looked up in what was observed of that character's equipment,
/// bags, bank and mail. An item that is in none of them is reported as not found, never as missing.
/// </summary>
[ReadModel]
public record GearSetOverview(
    CharacterId CharacterId, bool IsDemo, bool EquipmentObserved, bool BagsObserved, bool BankObserved, GearSetView[] Sets)
{
    public static ISubject<IEnumerable<GearSetOverview>> GearSetsForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
            models.Observe<CharacterGearSets>(sets => sets.WorkspaceId == workspaceId),
            models.Observe<ItemInfo>(item => item.WorkspaceId == workspaceId),
            (characters, sets, items) => Compose(characterId, characters, sets, items))
        .AsLiveQuery();

    static IEnumerable<GearSetOverview> Compose(
        CharacterId characterId, IEnumerable<CharacterDetail> characters, IEnumerable<CharacterGearSets> gearSets, IEnumerable<ItemInfo> items)
    {
        if (characters.FirstOrDefault(candidate => candidate.Id == characterId) is not { } character) return [];
        var names = items.GroupBy(item => item.Observation.ItemId).ToDictionary(group => group.Key, group => group.First().Observation.Name);
        var equipped = Known(character.Equipment?.Completeness) ? character.Equipment!.Slots.Select(slot => slot.ItemId).ToHashSet() : [];
        var bags = ItemIds(character.Bags);
        var bank = ItemIds(character.Bank);
        var mail = ItemIds(character.Mail);

        GearSetSlotView Slot(GearSetSlot slot)
        {
            var place = slot.ItemId switch
            {
                null => GearSetItemPlace.EmptySlot,
                { } id when equipped.Contains(id) => GearSetItemPlace.Equipped,
                { } id when bags.Contains(id) => GearSetItemPlace.Bags,
                { } id when bank.Contains(id) => GearSetItemPlace.Bank,
                { } id when mail.Contains(id) => GearSetItemPlace.Mail,
                _ => GearSetItemPlace.NotFound
            };
            var name = slot.Slot == 0 ? "Ammo" : GearSlots.Names[slot.Slot - 1];
            return new(slot.Slot, name, slot.ItemId, slot.ItemId is { } itemId ? names.GetValueOrDefault(itemId) : null, place);
        }

        var views = (gearSets.FirstOrDefault(sets => sets.Id == characterId)?.Sets ?? [])
            .OrderBy(set => set.Source).ThenBy(set => set.Name, StringComparer.Ordinal)
            .Select(set =>
            {
                var slots = set.Slots.Where(slot => slot.Slot >= 0 && slot.Slot <= GearSlots.Names.Length).Select(Slot).ToArray();
                return new GearSetView(set.Name, set.Source, set.ObservedAt, set.ImportedAt, slots, slots.Count(slot => slot.Place == GearSetItemPlace.NotFound));
            });
        return [new(character.Id, character.IsDemo, Known(character.Equipment?.Completeness),
            Known(character.Bags?.Completeness), Known(character.Bank?.Completeness), [.. views])];
    }

    static HashSet<int> ItemIds(InventorySection? section) =>
        section is { Items: { } items } && Known(section.Completeness)
            ? items.Where(item => item.Quantity > 0).Select(item => item.ItemId).ToHashSet() : [];

    static bool Known(SectionCompleteness? completeness) => completeness is not (null or SectionCompleteness.Unknown);
}

/// <summary>
/// One gear set with its slots resolved against the character's observed inventory.
/// </summary>
/// <param name="Name">The name the player gave the set.</param>
/// <param name="Source">The addon the set came from.</param>
/// <param name="ObservedAt">When the addon saved the set, if the file said.</param>
/// <param name="ImportedAt">When the file was imported.</param>
/// <param name="Slots">The slots the set changes.</param>
/// <param name="NotFound">How many of the set's items are in none of the observed sections.</param>
public record GearSetView(string Name, GearSetAddon Source, DateTimeOffset? ObservedAt, DateTimeOffset ImportedAt, GearSetSlotView[] Slots, int NotFound);

public record GearSetSlotView(int Slot, string SlotName, int? ItemId, string? ItemName, GearSetItemPlace Place);

/// <summary>
/// Where a gear set item was last observed on its character. Matching is by item id only.
/// </summary>
public enum GearSetItemPlace
{
    EmptySlot = 0,
    Equipped = 1,
    Bags = 2,
    Bank = 3,
    Mail = 4,
    NotFound = 5
}
