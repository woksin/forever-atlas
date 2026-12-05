namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class PvpProgressSavedVariables
{
    internal static ExportedPvpProgress Read(SavedVariablesFields section, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (section.Int32("version") != ExportedPvpProgress.CurrentVersion)
            throw section.Shape("version", "is unsupported; update Forever Atlas", "supportedVersion", "unsupportedVersion");

        if (section.OptionalBoolean("verified") != false)
            throw section.Invalid("verified", "must be false for a version 1 PvP observation");

        var result = new ExportedPvpProgress(
            ExportedPvpProgress.CurrentVersion, completeness, observedAt ?? section.Timestamp("observedAt"), false)
        {
            Honor = section.OptionalInt32("honor"),
            RankPoints = section.OptionalInt32("rankPoints"),
            Rank = section.OptionalInt32("rank"),
            WeeklyHonor = section.OptionalInt32("weeklyHonor"),
            WeeklyRankPoints = section.OptionalInt32("weeklyRankPoints"),
            NextRankThresholdMin = section.OptionalInt32("nextRankThresholdMin"),
            NextRankThresholdMax = section.OptionalInt32("nextRankThresholdMax"),
            WeeklyCapMin = section.OptionalInt32("weeklyCapMin"),
            WeeklyCapMax = section.OptionalInt32("weeklyCapMax"),
            WeeklyResetsAt = section.OptionalTimestamp("weeklyResetsAt"),
        };
        return result.IsValid() ? result : throw section.Invalid("version", "requires a dated partial PvP capture with valid observations");
    }
}
