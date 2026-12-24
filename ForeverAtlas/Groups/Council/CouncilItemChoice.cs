using ForeverAtlas.Groups.LootProfile;
using Profile = ForeverAtlas.Groups.LootProfile.LootProfile;

namespace ForeverAtlas.Groups.Council;

internal static class CouncilItemChoice
{
    internal static IEnumerable<int> SlotsFor(int item, Profile profile) =>
        (profile.Targets ?? []).Where(row => row.ItemId == item).Select(row => row.Slot)
            .Concat((profile.UpgradeDeltas?.Targets ?? []).Where(row => row.ItemId == item).Select(row => row.Slot))
            .Concat((profile.Equipped?.Slots ?? []).Where(row => row.ItemId == item).Select(row => row.Slot));

    // A slot that does not hold the item yet comes first, so a wanted second copy is not described by the worn one.
    // Then the best-ranked target (unknown rank last), then the lowest slot; 0 when the profile does not report the item.
    internal static (LootProfileTarget? Target, int Slot) For(int item, Profile profile)
    {
        var targets = (profile.Targets ?? []).Where(row => row.ItemId == item).ToArray();
        var worn = (profile.Equipped?.Slots ?? []).Where(row => row.ItemId == item).Select(row => row.Slot).ToHashSet();
        var choice = SlotsFor(item, profile).Distinct()
            .Select(slot => (Target: targets.FirstOrDefault(row => row.Slot == slot), Slot: slot))
            .OrderBy(row => worn.Contains(row.Slot)).ThenBy(row => row.Target is null)
            .ThenBy(row => row.Target?.Rank ?? int.MaxValue).ThenBy(row => row.Slot);
        return choice.FirstOrDefault();
    }
}
