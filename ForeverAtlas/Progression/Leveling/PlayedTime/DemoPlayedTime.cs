using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Progression.Leveling.PlayedTime;

/// <summary>Synthetic snapshots for the demo workspace. The numbers are invented and are not game data.</summary>
public static class DemoPlayedTime
{
    /// <summary>Two sessions with a level-up and two played-time observations, ending at <paramref name="observedAt"/>.</summary>
    public static ExportedPlayedTime Leveling(string key, int level, DateTimeOffset observedAt)
    {
        var first = observedAt.AddDays(-2);
        var second = observedAt.AddHours(-3);
        ObservedProgressSnapshot[] snapshots =
        [
            new($"{key}-1", ProgressSnapshotReason.Login, first, 1, level - 1, 9_000, 21_000),
            new($"{key}-2", ProgressSnapshotReason.Played, first.AddMinutes(1), 2, level - 1, 9_050, 21_000, null, 90_000, 5_400),
            new($"{key}-3", ProgressSnapshotReason.LevelUp, first.AddHours(2), 3, level, 300, 22_400),
            new($"{key}-4", ProgressSnapshotReason.Logout, first.AddHours(3), 4, level, 4_800, 22_400),
            new($"{key}-5", ProgressSnapshotReason.Login, second, 5, level, 4_800, 22_400, 3_000),
            new($"{key}-6", ProgressSnapshotReason.Played, observedAt.AddMinutes(-5), 6, level, 15_200, 22_400, null, 111_240, 14_100),
            new($"{key}-7", ProgressSnapshotReason.Logout, observedAt, 7, level, 15_600, 22_400)
        ];
        return new(ExportedPlayedTime.CurrentVersion, SectionCompleteness.Partial, observedAt, snapshots);
    }

    /// <summary>A single played-time observation: a total, but no pace and no completed level.</summary>
    public static ExportedPlayedTime SingleObservation(string key, int level, DateTimeOffset observedAt) =>
        new(ExportedPlayedTime.CurrentVersion, SectionCompleteness.Partial, observedAt,
        [
            new($"{key}-1", ProgressSnapshotReason.Login, observedAt.AddMinutes(-40), 1, level, 1_200, 8_700),
            new($"{key}-2", ProgressSnapshotReason.Played, observedAt, 2, level, 2_600, 8_700, null, 30_600, 4_500)
        ]);
}
