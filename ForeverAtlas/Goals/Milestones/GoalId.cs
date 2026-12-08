namespace ForeverAtlas.Goals.Milestones;

public record GoalId(Guid Value) : ConceptAs<Guid>(Value);
