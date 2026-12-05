using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Inventory.MailRouting;

/// <summary>
/// How one container of a character was observed. An unobserved container is unknown, never empty. An observed
/// container without a date (some imports record none) has an unknown age: <paramref name="ObservedAt"/> is null.
/// </summary>
/// <param name="IsObserved">Whether any observation of the container exists.</param>
/// <param name="Knowledge">Known, stale or unknown, by the shared seven day rule.</param>
/// <param name="Completeness">Partial means the quantities are a lower bound. Null when not observed.</param>
/// <param name="ObservedAt">When the container was observed, if the source said.</param>
public record ObservedSectionAge(bool IsObserved, string Knowledge, SectionCompleteness? Completeness, DateTimeOffset? ObservedAt);

/// <summary>
/// What a character can put in a mail: its observed bags and bank. Mail, auction listings and equipped items are not sources.
/// </summary>
sealed record ObservedStock(ObservedContainer Bags, ObservedContainer Bank)
{
    internal static ObservedStock Of(CharacterDetail character, DateTimeOffset now) =>
        new(ObservedContainer.Of(character.Bags, now), ObservedContainer.Of(character.Bank, now));

    internal bool IsFullyObserved => Bags.Age.IsObserved && Bank.Age.IsObserved;

    internal bool IsObserved => Bags.Age.IsObserved || Bank.Age.IsObserved;

    internal IEnumerable<int> ItemIds => Bags.Quantities.Keys.Union(Bank.Quantities.Keys).Order();

    internal long Quantity(int itemId) => Bags.Quantities.GetValueOrDefault(itemId) + Bank.Quantities.GetValueOrDefault(itemId);
}

/// <summary>
/// One container's stacks, summed per item and, apart, per item and observed binding. A null binding is a stack
/// whose source did not say: unknown, never unbound (ADR 0128).
/// </summary>
sealed record ObservedContainer(
    ObservedSectionAge Age, IReadOnlyDictionary<int, long> Quantities, IReadOnlyDictionary<(int ItemId, bool? Bound), long> ByBinding)
{
    static readonly ObservedContainer _unknown =
        new(new(false, Knowledge.Unknown, null, null), new Dictionary<int, long>(), new Dictionary<(int, bool?), long>());

    internal long Quantity(int itemId, bool? bound) => ByBinding.GetValueOrDefault((itemId, bound));

    internal static ObservedContainer Of(InventorySection? section, DateTimeOffset now) =>
        section?.Items is not { } items || section.Completeness == SectionCompleteness.Unknown
            ? _unknown
            : new(new(true, Knowledge.Of(section.Completeness, section.ObservedAt, now), section.Completeness, section.ObservedAt),
                items.Where(item => item.Quantity > 0).GroupBy(item => item.ItemId)
                    .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Quantity)),
                items.Where(item => item.Quantity > 0).GroupBy(item => (item.ItemId, item.Bound))
                    .ToDictionary(group => group.Key, group => group.Sum(item => (long)item.Quantity)));
}
