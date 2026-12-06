using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Leveling.Eta;

namespace ForeverAtlas.Progression.Leveling;

/// <summary>A player-stated target for one character, by the end of a local calendar day.</summary>
public record LevelingTarget(CharacterId CharacterId, int Level, string Date)
{
    internal const int MaximumLevel = LevelingEta.ForeverLevelCap;
    internal const int MaximumTargets = 1000;

    internal bool IsValid() => CharacterId is not null && CharacterId != CharacterId.NotSet &&
        Level is >= 1 and <= MaximumLevel && TryDate(Date, out _);

    internal bool IsEditableDate(DateTimeOffset now) => TryDate(Date, out var date) &&
        date >= DateOnly.FromDateTime(now.UtcDateTime).AddDays(-1) && date <= DateOnly.FromDateTime(now.UtcDateTime).AddYears(5).AddDays(1);

    // A backup or undo can restore a historical target, without making it a valid new deadline today.
    static bool TryDate(string? value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date) && date.Year is >= 2020 and <= 2100;
}
