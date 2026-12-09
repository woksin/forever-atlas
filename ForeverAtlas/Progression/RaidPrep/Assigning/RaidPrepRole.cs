namespace ForeverAtlas.Progression.RaidPrep.Assigning;

/// <summary>The role used to assign a raid preparation checklist.</summary>
public record RaidPrepRole(string Value) : ConceptAs<string>(Value);
