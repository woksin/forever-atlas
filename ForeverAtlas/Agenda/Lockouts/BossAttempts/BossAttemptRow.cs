using System.Globalization;

namespace ForeverAtlas.Agenda.Lockouts.BossAttempts;

/// <summary>One boss and difficulty in the source addon's own identifiers. Null metrics were not observed.</summary>
public sealed record BossAttemptRow(string? Instance, string Boss, string Difficulty, int? Kills, int? Wipes, double? BestSeconds, double? LastSeconds);

// Shared by the desktop adapter and the import command so an expanded input cannot bypass the storage limits.
internal static class BossAttemptLimits
{
    internal const string Dbm = "DBM";
    internal const string BigWigs = "BigWigs";
    internal const string Layout = "candidate-0";
    internal const int MaxFileBytes = 256 * 1024;
    internal const int MaxRows = 256;
    internal const int MaxBosses = 128;
    internal const int MaxDifficulties = 8;
    internal const int MaxIdentifierLength = 10;
    internal const int MaxCount = 1_000_000;
    internal const double MaxSeconds = 48 * 60 * 60;
    internal static readonly IReadOnlyList<string> DbmDifficulties = ["normal", "heroic", "normal10", "heroic10", "normal25", "heroic25", "mythic", "lfr"];

    internal static bool IsIdentifier(string? id) => id is { Length: > 0 and <= MaxIdentifierLength } &&
        id[0] != '0' && id.All(char.IsAsciiDigit) && int.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var numeric) && numeric > 0;

    internal static bool HasMetric(BossAttemptRow row) =>
        row.Kills.HasValue || row.Wipes.HasValue || row.BestSeconds.HasValue || row.LastSeconds.HasValue;

    internal static bool IsBounded(string addon, BossAttemptRow[]? rows)
    {
        if (addon is not (Dbm or BigWigs) || rows is null || rows.Length > MaxRows || rows.Any(row => !IsValid(addon, row))) return false;
        var bosses = rows.GroupBy(row => (row.Instance, row.Boss)).ToArray();
        return bosses.Length <= MaxBosses && bosses.All(boss =>
            boss.Count() <= MaxDifficulties && boss.Select(row => row.Difficulty).Distinct(StringComparer.Ordinal).Count() == boss.Count());
    }

    static bool IsValid(string addon, BossAttemptRow? row) => row is not null && IsIdentifier(row.Boss) &&
        (addon == Dbm ? row.Instance is null && DbmDifficulties.Contains(row.Difficulty)
            : IsIdentifier(row.Instance) && IsIdentifier(row.Difficulty)) &&
        HasMetric(row) && ValidCount(row.Kills) && ValidCount(row.Wipes) && ValidTime(row.BestSeconds) && ValidTime(row.LastSeconds);

    static bool ValidCount(int? value) => value is null or (>= 0 and <= MaxCount);
    static bool ValidTime(double? value) => value is null or (> 0 and <= MaxSeconds);
}
