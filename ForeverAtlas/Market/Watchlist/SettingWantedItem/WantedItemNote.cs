using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Market.Watchlist.SettingWantedItem;

public record WantedItemNote(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator WantedItemNote?(string? value) => value is null ? null : new(value);
}
