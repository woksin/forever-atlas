namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class ForeverProgressionSavedVariables
{
    internal static ExportedForeverProgression Read(SavedVariablesFields section, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (section.Int32("version") != 1 || completeness != SectionCompleteness.Partial || observedAt is null)
            throw section.Invalid("version", "requires a dated, partial Forever progression v1 section");

        var points = ReadPart(section, "legacyPoints", fields => new LegacyPointObservation(fields.Timestamp("observedAt"),
            fields.Int32("pool"), fields.Int32("spent")));
        var rank = ReadPart(section, "wellRested", fields => new WellRestedObservation(fields.Timestamp("observedAt"), fields.Int32("rank")));
        var challenges = ReadPart(section, "challenges", fields => new LegacyChallengeObservation(fields.Timestamp("observedAt"),
            fields.Array("rows", Challenge, LegacyChallengeObservation.MaximumRows) ?? []));
        var books = ReadPart(section, "libraryBooks", fields => new LibraryBookObservation(fields.Timestamp("observedAt"),
            fields.Array("rows", row => new ObservedLibraryBook(row.PositiveInt32("questId")), LibraryBookObservation.MaximumRows) ?? []));
        var result = new ExportedForeverProgression(points, rank, challenges, books) { Version = 1 };
        return result.IsValid() ? result : throw section.Invalid("version", "requires valid Forever progression readings");
    }

    internal static ExportedForeverProgression? FromAltsForever(long? rawPool, long? rawSpent, long? rawRank)
    {
        var pool = NonnegativeInt(rawPool);
        var spent = NonnegativeInt(rawSpent);
        if (spent > pool) spent = null;
        var rank = rawRank is >= 0 and <= 5 ? (int?)rawRank : null;
        var points = pool.HasValue || spent.HasValue ? new LegacyPointObservation(null, pool, spent) : null;
        var result = new ExportedForeverProgression(points, rank.HasValue ? new(null, rank) : null) { Version = 1 };
        return result.IsValid() ? result : null;
    }

    static int? NonnegativeInt(long? value) => value is >= 0 and <= int.MaxValue ? (int?)value : null;

    static ObservedLegacyChallenge Challenge(SavedVariablesFields fields) => new(fields.PositiveInt32("achievementId"),
        fields.OptionalText("title"), fields.OptionalBoolean("completed") ?? throw fields.Invalid("completed", "must be a boolean"),
        fields.PositiveInt32("rewardPoints"));

    static T? ReadPart<T>(SavedVariablesFields section, string key, Func<SavedVariablesFields, T> read) where T : class
    {
        if (section.OptionalObject(key) is not { } fields) return null;
        var part = read(fields);
        fields.WarnAboutUnknownFields();
        return part;
    }
}
