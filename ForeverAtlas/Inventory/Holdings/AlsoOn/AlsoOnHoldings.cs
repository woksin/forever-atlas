using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Addon.Export;
using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Inventory.Holdings.AlsoOn;

internal sealed record AlsoOnItem(int ItemId, AlsoOnOwner[] Owners);
internal sealed record AlsoOnOwner(int CharacterIndex, long ObservedAt, int? Bags, int? Bank, int? Mail, int? Auction);

internal static class AlsoOnHoldings
{
    internal const int LifetimeSeconds = 86400;
    const int MaximumCharacters = 8;
    const int MaximumItems = 100;

    internal static CharacterDetail[] CharactersFor(IEnumerable<CharacterDetail> characters, CharacterId viewer, AccountAlias account, Guid[] roster)
    {
        var rosterIds = roster.ToHashSet();
        return [.. characters.Where(character => !character.IsDemo && character.Id != viewer && character.AccountAlias == account)
            .Where(character => rosterIds.Contains(character.Id.Value) && IsDisplayName(character.Name.Value))
            .OrderByDescending(character => character.LastObservedAt).ThenBy(character => character.Id.Value).Take(MaximumCharacters)];
    }

    internal static AlsoOnItem[] ItemsFor(CharacterDetail[] characters, DateTimeOffset now) =>
        [.. characters.SelectMany((character, index) => HoldingsFor(character, index + 1, now))
            .GroupBy(entry => entry.ItemId)
            .Select(group => new AlsoOnItem(group.Key, [.. group.Select(entry => entry.Owner)]))
            .OrderByDescending(item => item.Owners.Max(owner => owner.ObservedAt)).ThenBy(item => item.ItemId).Take(MaximumItems)];

    static IEnumerable<(int ItemId, AlsoOnOwner Owner)> HoldingsFor(CharacterDetail character, int index, DateTimeOffset now)
    {
        var earliest = DateTimeOffset.FromUnixTimeSeconds(Math.Max(1, now.ToUnixTimeSeconds() - LifetimeSeconds));
        return AccountSnapshot.HoldingsOf(character, now, cashOnDelivery: false)
            .Where(holding => holding.ItemId > 0 && holding.Location is not InventoryLocation.Equipped)
            .Where(holding => holding.ObservedAt >= earliest && holding.ObservedAt <= now)
            .GroupBy(holding => holding.ItemId)
            .Select(group => (ItemId: group.Key, Owner: OwnerFor(index, group)))
            .Where(entry => entry.Owner is not null)
            .Select(entry => (entry.ItemId, entry.Owner!));
    }

    static AlsoOnOwner? OwnerFor(int index, IEnumerable<Holding> holdings)
    {
        var locations = holdings.GroupBy(holding => holding.Location)
            .Select(group => new { group.Key, Quantity = group.Sum(holding => holding.Quantity), ObservedAt = group.Min(holding => holding.ObservedAt) })
            .Where(location => location.Quantity is > 0 and <= int.MaxValue)
            .ToDictionary(location => location.Key);
        if (locations.Count == 0) return null;

        return new(index, locations.Values.Min(location => location.ObservedAt!.Value.ToUnixTimeSeconds()),
            Count(InventoryLocation.Bags), Count(InventoryLocation.Bank), Count(InventoryLocation.Mail), Count(InventoryLocation.AuctionListing));

        int? Count(string location) => locations.TryGetValue(location, out var observed) ? (int)observed.Quantity : null;
    }

    static bool IsDisplayName(string value) => AddonExportScope.Fits(value, 64) && value == AddonExportScope.Clean(value) &&
        !value.Any(character => char.GetUnicodeCategory(character) is UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator);
}
