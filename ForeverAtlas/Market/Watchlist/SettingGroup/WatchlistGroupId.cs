namespace ForeverAtlas.Market.Watchlist.SettingGroup;

public record WatchlistGroupId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static implicit operator WatchlistGroupId(Guid value) => new(value);
}
