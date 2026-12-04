namespace ForeverAtlas.Content;

public record FactId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<FactId>
{
    public static readonly FactId NotSet = new(Guid.Empty);

    public static FactId New() => new(Guid.NewGuid());

    public static implicit operator FactId(Guid value) => new(value);
}
