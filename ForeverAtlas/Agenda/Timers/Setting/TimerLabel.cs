namespace ForeverAtlas.Agenda.Timers.Setting;

public record TimerLabel(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator TimerLabel(string value) => new(value);
}
