namespace ForeverAtlas.Today;

/// <summary>A client visit timestamp in the visit window's UTC wire format.</summary>
public record VisitTimestamp(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator VisitTimestamp(string value) => new(value);
}
