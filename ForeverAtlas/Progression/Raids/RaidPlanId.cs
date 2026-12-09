namespace ForeverAtlas.Progression.Raids;

public record RaidPlanId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<RaidPlanId>
{
    public static readonly RaidPlanId NotSet = new(Guid.Empty);

    public static RaidPlanId New() => new(Guid.NewGuid());

    public static implicit operator RaidPlanId(Guid value) => new(value);
}
