namespace ForeverAtlas.Agenda.WeekPlan;

public record WeekBlockDurationMinutes(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator WeekBlockDurationMinutes(int value) => new(value);
}
