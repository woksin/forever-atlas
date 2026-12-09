namespace ForeverAtlas.Market.Watchlist.DismissingAlert;

public record WatchlistObservationKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator WatchlistObservationKey(string value) => new(value);
}
