using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

/// <summary>One dated, partial capture. Missing values are not readings of zero.</summary>
public record ExportedPvpProgress(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    [property: JsonRequired] bool Verified)
{
    public const int CurrentVersion = 1;

    public int? Honor { get; init; }
    public int? RankPoints { get; init; }
    public int? Rank { get; init; }
    public int? WeeklyHonor { get; init; }
    public int? WeeklyRankPoints { get; init; }
    public int? NextRankThresholdMin { get; init; }
    public int? NextRankThresholdMax { get; init; }
    public int? WeeklyCapMin { get; init; }
    public int? WeeklyCapMax { get; init; }
    public DateTimeOffset? WeeklyResetsAt { get; init; }

    public bool IsValid() => ValidHeader() && ValidAmounts() && HasReading() &&
        ValidBounds(NextRankThresholdMin, NextRankThresholdMax) && ValidBounds(WeeklyCapMin, WeeklyCapMax);

    bool ValidHeader() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial && !Verified &&
        ObservedAt > DateTimeOffset.UnixEpoch && (WeeklyResetsAt is null || WeeklyResetsAt > ObservedAt);

    bool ValidAmounts() => Rank is not (< 0 or > 14) && Honor is not < 0 && RankPoints is not < 0 &&
        WeeklyHonor is not < 0 && WeeklyRankPoints is not < 0;

    bool HasReading() => (Honor ?? RankPoints ?? Rank ?? WeeklyHonor ?? WeeklyRankPoints ?? NextRankThresholdMin ?? WeeklyCapMin) is not null;

    static bool ValidBounds(int? minimum, int? maximum) =>
        (minimum is null && maximum is null) || (minimum is >= 0 && maximum >= minimum);
}
