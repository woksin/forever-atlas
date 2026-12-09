namespace ForeverAtlas.Agenda.WeekPlan;

public record WeekBlockStartMinute(int Value) : ConceptAs<int>(Value)
{
    public static implicit operator WeekBlockStartMinute(int value) => new(value);
}
