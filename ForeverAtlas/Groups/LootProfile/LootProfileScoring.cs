using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;
using ForeverAtlas.Progression.Gear.UpgradeScales;

namespace ForeverAtlas.Groups.LootProfile;

sealed class LootProfileScoring(EquipmentSection? equipment, int? level, UpgradeScale? scale, Dictionary<int, ItemInfoObservation> items)
{
    readonly UpgradeStatWeight[] _weights = scale?.Weights ?? [];

    internal LootProfileDeltas Deltas(GearTarget[] targets) =>
        new(scale?.Name, "Weighted sum, not a simulation", ["Random suffixes", "Enchants", "Set bonuses", "Class restrictions",
            "Proficiencies", "Unique-equip rules", "Effects on other slots"],
            [.. targets.Select(target => new LootProfileDelta(target.Slot, target.ItemId, TargetScore(target) - EquippedScore(target.Slot)))]);

    // A target has only an item ID; use the observed base stats, not those of a particular instance.
    decimal? TargetScore(GearTarget target)
    {
        var item = items.GetValueOrDefault(target.ItemId);
        return CanEquip(item, target.Slot) ? Score(item?.Stats) : null;
    }

    bool CanEquip(ItemInfoObservation? item, int slot) =>
        item is { EquipSlot: { } token, RequiredLevel: { } required } && GearSlots.For(token).Contains(slot) &&
        (required <= 0 || level >= required);

    decimal? EquippedScore(int slot) => equipment?.Slots.FirstOrDefault(row => row.Slot == slot) switch
    {
        // For the equipped instance, ADR 0112 requires positive suffix-free evidence.
        { SuffixFree: true } equipped => Score(items.GetValueOrDefault(equipped.ItemId)?.Stats),
        null when equipment?.EmptySlots?.Contains(slot) == true => 0m,
        _ => null
    };

    decimal? Score(ObservedItemStat[]? stats) => stats is null || _weights.Length == 0 ? null :
        _weights.Sum(weight => weight.Weight * (stats.FirstOrDefault(stat => stat.Token == weight.Token)?.Value ?? 0));
}
