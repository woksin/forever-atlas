namespace ForeverAtlas.Professions.Pace;

/// <summary>A skill value or a gap at an observation time, without pace or target extrapolation.</summary>
public record SkillReading(DateTimeOffset At, int? Value);
