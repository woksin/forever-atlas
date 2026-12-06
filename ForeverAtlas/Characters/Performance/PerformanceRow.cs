using System.Text;

namespace ForeverAtlas.Characters.Performance;

/// <summary>One completed encounter with evidence about the mapped character only.</summary>
public sealed record PerformanceRow(int EncounterId, string EncounterName, DateTimeOffset EndedAt, decimal DurationSeconds,
    decimal? DamageDone, decimal? HealingDone, decimal? DamageTaken, int? Deaths);

public static class PerformanceLimits
{
    public const string Layout = "details-character-candidate-1";
    public const int MaxRows = 128;
    public const int MaxEncounterId = 1_000_000;
    public const int MaxDeaths = 256;
    public const decimal MaxTotal = 1_000_000_000_000m;
    public const decimal MinDuration = 0.1m;
    public const decimal MaxDuration = 4 * 60 * 60;
    public const int MaxNameBytes = 120;
    public const int MaxBodyBytes = 128 * 1024;

    public static bool ValidEncounterName(string? name) => name is { Length: > 0 and <= MaxNameBytes } &&
        Encoding.UTF8.GetByteCount(name) <= MaxNameBytes && name.Any(char.IsLetter) &&
        !name.Contains('|') && !name.Any(char.IsControl);

    public static bool ValidRow(PerformanceRow? row, DateTimeOffset fileModifiedAt) => row is not null &&
        row.EncounterId is > 0 and <= MaxEncounterId && ValidEncounterName(row.EncounterName) &&
        row.EndedAt > DateTimeOffset.UnixEpoch && row.EndedAt <= fileModifiedAt &&
        row.DurationSeconds is >= MinDuration and <= MaxDuration &&
        ValidTotal(row.DamageDone) && ValidTotal(row.HealingDone) && ValidTotal(row.DamageTaken) &&
        row.Deaths is null or (>= 0 and <= MaxDeaths) &&
        (row.DamageDone is not null || row.HealingDone is not null || row.DamageTaken is not null || row.Deaths is > 0);

    static bool ValidTotal(decimal? total) => total is null or (>= 0 and <= MaxTotal);
}
