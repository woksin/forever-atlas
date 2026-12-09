namespace ForeverAtlas.Progression.Reputation.TurnIns.Saving;

/// <summary>The amount of reputation granted by one hand-in.</summary>
public record TurnInReputationGain(int Value) : ConceptAs<int>(Value);
