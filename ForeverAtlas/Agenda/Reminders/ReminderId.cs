namespace ForeverAtlas.Agenda.Reminders;

public record ReminderId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<ReminderId>
{
    public static readonly ReminderId NotSet = new(Guid.Empty);

    public static ReminderId New() => new(Guid.NewGuid());

    public static implicit operator ReminderId(Guid value) => new(value);
}
