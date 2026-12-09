namespace ForeverAtlas.Progression.Gear;

/// <summary>One of a character's equipment slots.</summary>
public record GearSlot(int Value) : ConceptAs<int>(Value);
