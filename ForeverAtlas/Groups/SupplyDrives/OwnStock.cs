using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Groups.SupplyDrives;

/// <summary>What the player's own characters hold of one item in bags and bank.</summary>
/// <param name="Quantity">The amount, or null when it is unknown. An unknown amount is never 0.</param>
/// <param name="Complete">Whether the bags and bank of every character were read completely. Otherwise the amount is a minimum.</param>
/// <param name="ObservedAt">The oldest reading behind the amount, or null when the amount is unknown.</param>
public record OwnStock(long? Quantity, bool Complete, DateTimeOffset? ObservedAt)
{
    internal static OwnStock For(AccountSnapshot stock, int itemId)
    {
        var sections = stock.Characters.SelectMany(character => new[] { character.Bags, character.Bank }).ToArray();
        var complete = sections.Length > 0 && sections.All(section =>
            section is { Completeness: SectionCompleteness.Complete, Items: not null } && section.ObservedAt <= stock.Now);
        var held = stock.Holdings.Where(holding => holding.ItemId == itemId && holding.IsTransferable && holding.Quantity > 0 &&
            holding.Knowledge != Knowledge.Unknown && holding.ObservedAt <= stock.Now).ToArray();
        if (held.Length > 0) return new(held.Sum(holding => holding.Quantity), complete, held.Min(holding => holding.ObservedAt));
        return complete ? new(0, true, sections.Min(section => section!.ObservedAt)) : new(null, false, null);
    }
}
