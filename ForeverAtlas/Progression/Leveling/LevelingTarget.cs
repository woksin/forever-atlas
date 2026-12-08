using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Progression.Leveling;

/// <summary>A target is for the end of a calendar day, not an instant in the server's time zone.</summary>
public record TargetDate(DateOnly Value) : ConceptAs<DateOnly>(Value)
{
    internal static bool TryParse(string? value, [NotNullWhen(true)] out TargetDate? date)
    {
        date = DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) &&
            IsSupportedYear(day) ? new(day) : null;
        return date is not null;
    }

    public bool IsEditableOn(DateOnly today) =>
        IsSupportedYear(Value) && Value >= today.AddDays(-1) && Value <= today.AddYears(5).AddDays(1);

    static bool IsSupportedYear(DateOnly day) => day.Year is >= 2020 and <= 2100;
}

public record TargetLevel(int Value) : ConceptAs<int>(Value)
{
    // The supported WoW Forever cap is documented in docs/product/ADDON_LANDSCAPE.md §2 (see ADR 0156).
    public const int Cap = 60;
    public bool IsSupported => Value is >= 1 and <= Cap;
}

public record LevelingTarget(CharacterId CharacterId, TargetLevel Level, TargetDate Date)
{
    public const int MaximumTargets = 1000;
}

/// <summary>The original nested event payload; its level is a number and its calendar date is an ISO string.</summary>
public record StoredLevelingTarget(CharacterId CharacterId, int Level, string Date)
{
    internal static StoredLevelingTarget From(LevelingTarget target) =>
        new(target.CharacterId, target.Level.Value, target.Date.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    internal LevelingTarget ToTarget() =>
        new(CharacterId, new(Level), new(DateOnly.ParseExact(Date, "yyyy-MM-dd", CultureInfo.InvariantCulture)));
}

/// <summary>Two absent values expect no current target. An edit or its inverse may not replace
/// an intervening choice, even if a different client made it.</summary>
public record TargetCondition(TargetLevel? Level, TargetDate? Date)
{
    public bool Matches(TargetLevel? level, TargetDate? date) => Level == level && Date == date;
}
