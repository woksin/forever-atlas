using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Progression.Gear.Targets.ReadingBoard;

public record GearTargetHolding(CharacterId CharacterId, string CharacterName, string Location, long Quantity, DateTimeOffset? ObservedAt);

/// <summary>A location sighting is not a claim on stock or proof that it can move between characters.</summary>
internal sealed class GearTargetHoldings(CharacterDetail[] roster, HashSet<int> itemIds, DateTimeOffset now)
{
    readonly ILookup<int, Holding> _byItem = roster.SelectMany(character => AccountSnapshot.HoldingsOf(character, now, cashOnDelivery: false))
        .Where(holding => itemIds.Contains(holding.ItemId) && holding.Location is InventoryLocation.Bags or InventoryLocation.Bank or InventoryLocation.Equipped)
        .ToLookup(holding => holding.ItemId);

    readonly bool _read = roster.All(character => FullyRead(character.Bags, now) && FullyRead(character.Bank, now) &&
        CompleteAndFresh(character.Equipment?.Completeness, character.Equipment?.ObservedAt, now));

    internal string StatusOf(int itemId) => _byItem[itemId].Any(holding => holding.Knowledge == Knowledge.Known && holding.ObservedAt <= now)
        ? "observed"
        : _read ? "missing" : "notRead";

    internal GearTargetHolding[] For(int itemId) => [.. _byItem[itemId]
        .OrderBy(holding => holding.CharacterName, StringComparer.OrdinalIgnoreCase).ThenBy(holding => holding.Location, StringComparer.Ordinal)
        .Select(holding => new GearTargetHolding(holding.CharacterId, holding.CharacterName, holding.Location, holding.Quantity, holding.ObservedAt))];

    static bool FullyRead(InventorySection? section, DateTimeOffset now) => section?.Items is not null &&
        CompleteAndFresh(section.Completeness, section.ObservedAt, now);

    static bool CompleteAndFresh(SectionCompleteness? completeness, DateTimeOffset? observedAt, DateTimeOffset now) =>
        completeness == SectionCompleteness.Complete && observedAt <= now && Knowledge.Of(completeness, observedAt, now) == Knowledge.Known;
}
