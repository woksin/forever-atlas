namespace ForeverAtlas.Progression.Leveling.TargetSetting;

/// <summary>Unparsed target date text, so the command checks the active workspace before validating the calendar day.</summary>
public record TargetDateInput(string Value) : ConceptAs<string>(Value);
