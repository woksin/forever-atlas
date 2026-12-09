namespace ForeverAtlas.Agenda.Instances.Logging;

public record InstanceName(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator InstanceName(string value) => new(value);
}
