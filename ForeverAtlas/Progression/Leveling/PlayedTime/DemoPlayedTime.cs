using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Progression.Leveling.PlayedTime;

/// <summary>Synthetic snapshots for the demo workspace. The numbers are invented and are not game data.</summary>
public static class DemoPlayedTime
{
    /// <summary>Three level starts and played-time observations for two completed levels, ending at <paramref name="observedAt"/>.</summary>
    public static ExportedPlayedTime Leveling(string key, int level, DateTimeOffset observedAt)
    {
        var first = observedAt.AddDays(-2);
        var second = observedAt.AddHours(-3);
        ObservedProgressSnapshot[] snapshots =
        [
            new($"{key}-earlier-login", ProgressSnapshotReason.Login, first.AddHours(-27), 1, level - 3),
            new($"{key}-earlier-up", ProgressSnapshotReason.LevelUp, first.AddDays(-1), 2, level - 2, 0, 20_000),
            new($"{key}-earlier-played", ProgressSnapshotReason.Played, first.AddHours(-22), 3, level - 2, 10_000, 20_000, null, 80_000, 4_000),
            new($"{key}-middle-login", ProgressSnapshotReason.Login, first.AddHours(-4), 4, level - 2, 14_000, 20_000),
            new($"{key}-middle-up", ProgressSnapshotReason.LevelUp, first.AddHours(-2), 5, level - 1, 0, 21_000),
            new($"{key}-middle-logout", ProgressSnapshotReason.Logout, first.AddHours(-1), 6, level - 1, 7_000, 21_000),
            new($"{key}-1", ProgressSnapshotReason.Login, first, 7, level - 1, 9_000, 21_000),
            new($"{key}-2", ProgressSnapshotReason.Played, first.AddMinutes(1), 8, level - 1, 9_050, 21_000, null, 90_000, 5_400),
            new($"{key}-3", ProgressSnapshotReason.LevelUp, first.AddHours(2), 9, level, 300, 22_400),
            new($"{key}-4", ProgressSnapshotReason.Logout, first.AddHours(3), 10, level, 4_800, 22_400),
            new($"{key}-5", ProgressSnapshotReason.Login, second, 11, level, 4_800, 22_400, 3_000),
            new($"{key}-6", ProgressSnapshotReason.Played, observedAt.AddMinutes(-5), 12, level, 15_200, 22_400, null, 111_240, 14_100),
            new($"{key}-7", ProgressSnapshotReason.Logout, observedAt, 13, level, 15_600, 22_400)
        ];
        return new(ExportedPlayedTime.CurrentVersion, SectionCompleteness.Partial, observedAt, snapshots);
    }

    /// <summary>A fictional rested bank with uncapped gains and a repeatable plateau on one level.</summary>
    public static ExportedPlayedTime RestedBank(string key, int level, DateTimeOffset observedAt)
    {
        const int bar = 8_700;
        ObservedProgressSnapshot[] snapshots =
        [
            new($"{key}-rest-1", ProgressSnapshotReason.Logout, observedAt.AddHours(-12), 1, level, 200, bar, 200) { IsResting = true },
            new($"{key}-rest-2", ProgressSnapshotReason.Login, observedAt.AddHours(-11), 2, level, 200, bar, 1_100) { InitialLogin = true },
            new($"{key}-rest-3", ProgressSnapshotReason.Logout, observedAt.AddHours(-10), 3, level, 400, bar, 500) { IsResting = true },
            new($"{key}-rest-4", ProgressSnapshotReason.Login, observedAt.AddHours(-9), 4, level, 400, bar, 1_500) { InitialLogin = true },
            new($"{key}-rest-5", ProgressSnapshotReason.Logout, observedAt.AddHours(-8), 5, level, 600, bar, 1_000) { IsResting = true },
            new($"{key}-rest-6", ProgressSnapshotReason.Login, observedAt.AddHours(-7), 6, level, 600, bar, 2_100) { InitialLogin = true },
            new($"{key}-rest-7", ProgressSnapshotReason.Logout, observedAt.AddHours(-6), 7, level, 800, bar, 2_000) { IsResting = true },
            new($"{key}-rest-8", ProgressSnapshotReason.Login, observedAt.AddHours(-3), 8, level, 800, bar, 4_000) { InitialLogin = true },
            new($"{key}-rest-9", ProgressSnapshotReason.Logout, observedAt.AddHours(-2), 9, level, 800, bar, 4_000) { IsResting = true },
            new($"{key}-1", ProgressSnapshotReason.Login, observedAt.AddMinutes(-40), 10, level, 800, bar, 4_000) { InitialLogin = true },
            new($"{key}-2", ProgressSnapshotReason.Played, observedAt, 11, level, 2_600, bar, null, 30_600, 4_500),
            new($"{key}-rest-10", ProgressSnapshotReason.Logout, observedAt, 12, level, 2_600, bar, 3_500) { IsResting = true }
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
