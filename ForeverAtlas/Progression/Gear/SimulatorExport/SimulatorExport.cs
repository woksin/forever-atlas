using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Gear.SimulatorExport;

public record SimulatorItem(int Slot, int ItemId, int? EnchantId = null);

public record SimulatorLoadout(SimulatorItem[] Items, int[] MissingSlots, int[] ConflictingTargets);

/// <summary>Gear evidence for a simulator export; neither a character setup nor a simulation result.</summary>
[ReadModel]
public record SimulatorEquipment(bool IsDemo, DateTimeOffset? ObservedAt, SimulatorLoadout Equipped, SimulatorLoadout? WithTargets)
{
    [ExportAudienceAttribute(ExportAudience.Shareable)]
    public static ISubject<IEnumerable<SimulatorEquipment>> SimulatorEquipmentForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        Observable.CombineLatest(
            LinkedObservations.Observe(workspaceId, models).Select(rows => rows.Where(row => row.Id == characterId)),
            models.Observe<GearTargetList>(row => row.Id == workspaceId),
            (characters, lists) => characters.Select(character => Compose(character, lists.FirstOrDefault()))).AsLiveQuery();

    static SimulatorEquipment Compose(CharacterDetail character, GearTargetList? list)
    {
        var equipment = character.Equipment is { Completeness: not SectionCompleteness.Unknown } known ? known : null;
        var slots = Enumerable.Range(0, GearSlots.Names.Length + 1).ToArray(); // 0 is ammo.
        var equipped = (equipment?.Slots ?? []).Where(item => item.ItemId > 0 && slots.Contains(item.Slot))
            .GroupBy(item => item.Slot).Where(group => group.Count() == 1).ToDictionary(group => group.Key,
                group => new SimulatorItem(group.Key, group.First().ItemId, group.First().EnchantId is > 0 ? group.First().EnchantId : null));
        var missing = slots.Except(equipped.Keys).Except(equipment?.EmptySlots ?? []).ToArray();
        var targets = (list?.Targets ?? []).Where(target => target.CharacterId == character.Id).ToLookup(target => target.Slot);
        return new(character.IsDemo, equipment?.ObservedAt, new([.. equipped.Values.OrderBy(item => item.Slot)], missing, []),
            targets.Count == 0 ? null : Overlay(slots, equipped, missing, targets));
    }

    static SimulatorLoadout Overlay(int[] slots, Dictionary<int, SimulatorItem> equipped, int[] missing, ILookup<int, GearTarget> targets)
    {
        var items = new List<SimulatorItem>();
        var conflicts = new List<int>();
        foreach (var slot in slots)
        {
            var observed = equipped.GetValueOrDefault(slot);
            var candidates = targets[slot].Select(target => target.ItemId).Distinct().ToArray();
            if (candidates.Length > 1) conflicts.Add(slot);
            else if (candidates is [var item] && item != observed?.ItemId) items.Add(new(slot, item));
            else if (observed is not null) items.Add(observed);
        }

        return new([.. items], [.. missing.Where(slot => !targets.Contains(slot))], [.. conflicts]);
    }
}
