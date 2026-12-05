namespace ForeverAtlas.Agenda.WeekPlan;

public record WeekBlockId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<WeekBlockId>
{
    public static readonly WeekBlockId NotSet = new(Guid.Empty);

    public static WeekBlockId New() => new(Guid.NewGuid());

    public static implicit operator WeekBlockId(Guid value) => new(value);
}
