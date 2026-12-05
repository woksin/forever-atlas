namespace ForeverAtlas.Workshop.Production;

public record PlanId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<PlanId>
{
    public static PlanId New() => new(Guid.NewGuid());
}
