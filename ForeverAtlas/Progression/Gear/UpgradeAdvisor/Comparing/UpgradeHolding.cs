using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Progression.Gear.UpgradeAdvisor.Comparing;

record UpgradeHolding(int ItemId, bool? SuffixFree, CharacterId OwnerId, CharacterName Owner, string Location, long Quantity, UpgradeEvidence Evidence)
{
    internal static IEnumerable<UpgradeHolding> Of(CharacterDetail owner, CharacterId targetId, DateTimeOffset now) =>
    [
        .. FromSection(owner, owner.Bags, "Bags", now),
        .. FromSection(owner, owner.Bank, "Bank", now),
        .. (owner.Id == targetId ? [] : FromEquipment(owner, now))
    ];

    static IEnumerable<UpgradeHolding> FromSection(CharacterDetail owner, InventorySection? section, string location, DateTimeOffset now)
    {
        if (section is not { Completeness: not SectionCompleteness.Unknown, Items: { } items }) return [];
        var evidence = UpgradeEvidence.From(section.Source ?? $"{location} observation", section.Completeness, section.ObservedAt, now);
        return items.Where(row => row.Quantity > 0).GroupBy(row => (row.ItemId, row.SuffixFree))
            .Select(group => new UpgradeHolding(group.Key.ItemId, group.Key.SuffixFree, owner.Id, owner.Name, location, group.Sum(row => (long)row.Quantity), evidence));
    }

    static IEnumerable<UpgradeHolding> FromEquipment(CharacterDetail owner, DateTimeOffset now)
    {
        if (owner.Equipment is not { Completeness: not SectionCompleteness.Unknown } equipment) return [];
        var evidence = UpgradeEvidence.From("Equipment observation", equipment.Completeness, equipment.ObservedAt, now);
        return equipment.Slots.GroupBy(row => (row.ItemId, row.SuffixFree)).Select(group =>
            new UpgradeHolding(group.Key.ItemId, group.Key.SuffixFree, owner.Id, owner.Name, "Equipped", group.LongCount(), evidence));
    }
}
