using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Progression.Leveling;

/// <summary>A target is for the end of a calendar day, not an instant in the server's time zone.</summary>
public record TargetDate(DateOnly Value) : ConceptAs<DateOnly>(Value)
{
    public bool IsEditableOn(DateOnly today) => Value >= today.AddDays(-1) && Value <= today.AddYears(5).AddDays(1);
}

public record TargetLevel(int Value) : ConceptAs<int>(Value)
{
    public const int Cap = 60;
    public bool IsSupported => Value is >= 1 and <= Cap;
}

public record LevelingTarget(CharacterId CharacterId, TargetLevel Level, TargetDate Date)
{
    public const int MaximumTargets = 1000;
}

/// <summary>For a local inverse only: two absent values expect no current target. An inverse
/// may not replace an intervening choice, even if a different client made it.</summary>
public record TargetCondition(TargetLevel? Level, TargetDate? Date)
{
    public bool Matches(TargetLevel? level, TargetDate? date) => Level == level && Date == date;
}
