using System.Diagnostics.CodeAnalysis;

namespace ForeverAtlas.Market.Watchlist.SettingGroup;

public record WatchlistGroupName(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator WatchlistGroupName?(string? value) => value is null ? null : new(value);
}
