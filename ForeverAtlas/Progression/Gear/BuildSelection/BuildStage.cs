namespace ForeverAtlas.Progression.Gear.BuildSelection;

/// <summary>The progression stage of the selected target build.</summary>
public record BuildStage(string Value) : ConceptAs<string>(Value);
