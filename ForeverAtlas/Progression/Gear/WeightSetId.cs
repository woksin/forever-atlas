namespace ForeverAtlas.Progression.Gear;

public record WeightSetId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<WeightSetId>
{
    public static readonly WeightSetId NotSet = new(Guid.Empty);

    public static WeightSetId New() => new(Guid.NewGuid());

    public static implicit operator WeightSetId(Guid value) => new(value);
}
