namespace ForeverAtlas.Recap.WeeklyReview;

/// <summary>The ISO calendar day that opens the reviewed week.</summary>
public record ReviewWeekStart(string Value) : ConceptAs<string>(Value);
