using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// Independent, partial observations. Each successful reading keeps its own timestamp.
/// </summary>
public record ExportedForeverProgression(
    LegacyPointObservation? LegacyPoints = null,
    WellRestedObservation? WellRested = null,
    LegacyChallengeObservation? Challenges = null,
    LibraryBookObservation? LibraryBooks = null)
{
    public int Version { get; init; }

    internal bool IsValid() => Version == 1 && HasReading() &&
        (LegacyPoints?.IsValid() ?? true) && (WellRested?.IsValid() ?? true) &&
        (Challenges?.IsValid() ?? true) && (LibraryBooks?.IsValid() ?? true);

    bool HasReading() => LegacyPoints is not null || WellRested is not null || Challenges is not null || LibraryBooks is not null;
}

public record LegacyPointObservation(DateTimeOffset? ObservedAt, int? Pool, int? Spent)
{
    internal bool IsValid() => (Pool.HasValue || Spent.HasValue) && ValidCounts() &&
        (ObservedAt is null || ObservedAt > DateTimeOffset.UnixEpoch);

    bool ValidCounts() => (Pool is null or >= 0) && (Spent is null or >= 0) && !(Spent > Pool);
}

public record WellRestedObservation(DateTimeOffset? ObservedAt, int? Rank)
{
    internal bool IsValid() => Rank is >= 0 and <= 5 && (ObservedAt is null || ObservedAt > DateTimeOffset.UnixEpoch);
}

public record LegacyChallengeObservation(DateTimeOffset ObservedAt, ObservedLegacyChallenge[] Rows)
{
    internal const int MaximumRows = 512;

    internal bool IsValid() => ObservedAt > DateTimeOffset.UnixEpoch && Rows is { Length: > 0 and <= MaximumRows } &&
        Rows.All(row => row is { AchievementId: > 0, RewardPoints: > 0, Completed: not null } && ValidTitle(row.Title)) &&
        Rows.Select(row => row.AchievementId).Distinct().Count() == Rows.Length;

    static bool ValidTitle(string? title) => title is null || (title.Length <= 128 && !string.IsNullOrWhiteSpace(title) &&
        !title.Any(character => char.IsControl(character) || character == '|'));
}

public record ObservedLegacyChallenge(int AchievementId, string? Title, bool? Completed, int RewardPoints);

public record LibraryBookObservation(DateTimeOffset ObservedAt, ObservedLibraryBook[] Rows)
{
    internal const int MaximumRows = 128;

    internal bool IsValid() => ObservedAt > DateTimeOffset.UnixEpoch && Rows is { Length: > 0 and <= MaximumRows } &&
        Rows.All(row => row is { QuestId: > 0 }) && Rows.Select(row => row.QuestId).Distinct().Count() == Rows.Length;
}

public record ObservedLibraryBook(int QuestId);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("ForeverProgressionObserved")]
public record ForeverProgressionObserved(ImportBatchId BatchId, SourceName Source, ExportedForeverProgression Progression);
