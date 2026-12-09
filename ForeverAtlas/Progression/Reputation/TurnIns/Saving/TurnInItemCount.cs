namespace ForeverAtlas.Progression.Reputation.TurnIns.Saving;

/// <summary>The number of items consumed by one reputation hand-in.</summary>
public record TurnInItemCount(int Value) : ConceptAs<int>(Value);
