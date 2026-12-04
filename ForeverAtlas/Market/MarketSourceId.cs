namespace ForeverAtlas.Market;

/// <summary>
/// Identity of one provider's feed for one market scope. The stream of refresh outcomes for that pair.
/// </summary>
public record MarketSourceId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly MarketSourceId NotSet = new(Guid.Empty);

    public static MarketSourceId For(ProviderId providerId, MarketKey marketKey) =>
        new(MarketIdentifier.For("source", providerId.Value, marketKey.Value));

    public static implicit operator MarketSourceId(Guid value) => new(value);
}
