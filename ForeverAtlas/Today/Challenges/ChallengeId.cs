namespace ForeverAtlas.Today.Challenges;

public record ChallengeId(Guid Value) : ConceptAs<Guid>(Value);
