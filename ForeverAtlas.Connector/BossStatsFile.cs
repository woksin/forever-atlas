using System.Globalization;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Agenda.Lockouts.BossAttempts;

namespace ForeverAtlas.Connector;

/// <summary>Candidate layouts only, unverified until consented samples. No alternate scope or recursive search.</summary>
internal static class BossStatsFile
{
    static readonly LuaParseLimits _limits = new(MaxInputBytes: BossAttemptLimits.MaxFileBytes,
        MaxDepth: 8, MaxStringBytes: 512, MaxEntries: 8192, MaxEntriesPerTable: 1024, MaxNumberCharacters: 32) { MaxNodes = 20_000 };

    internal static BossAttemptRow[]? Read(string addon, string content)
    {
        var root = addon switch
        {
            BossAttemptLimits.Dbm => "DBM_StatsDB",
            BossAttemptLimits.BigWigs => "BigWigsStatsDB",
            _ => null
        };
        if (root is null || LuaDataParser.Parse(content, _limits).Values?.GetValueOrDefault(root) is not LuaTable stats) return null;

        var rows = (addon == BossAttemptLimits.Dbm ? DbmRows(stats) : BigWigsRows(stats))
            .Where(BossAttemptLimits.HasMetric).Take(BossAttemptLimits.MaxRows + 1).ToArray();
        // A populated but unfamiliar layout is not evidence that previously observed stats were cleared.
        if (rows.Length == 0 && stats.Entries.Count != 0) return null;
        return BossAttemptLimits.IsBounded(addon, rows) ? rows : null;
    }

    static IEnumerable<BossAttemptRow> DbmRows(LuaTable stats) =>
        from boss in Tables(stats)
        from difficulty in BossAttemptLimits.DbmDifficulties
        let fields = boss.Table
        select new BossAttemptRow(null, boss.Key, difficulty,
            Count(fields, difficulty + "Kills"), Count(fields, difficulty + "Wipes"),
            Seconds(fields, difficulty + "BestTime"), Seconds(fields, difficulty + "LastTime"));

    static IEnumerable<BossAttemptRow> BigWigsRows(LuaTable stats) =>
        from instance in Tables(stats)
        from boss in Tables(instance.Table)
        from difficulty in Tables(boss.Table)
        let fields = difficulty.Table
        select new BossAttemptRow(instance.Key, boss.Key, difficulty.Key,
            Count(fields, "kills"), Count(fields, "wipes"), Seconds(fields, "best"), Seconds(fields, "last"));

    static IEnumerable<(string Key, LuaTable Table)> Tables(LuaTable table)
    {
        foreach (var (key, value) in table.Entries)
            if (value is LuaTable child && Identifier(key) is { } id) yield return (id, child);
    }

    static string? Identifier(LuaValue key) => key switch
    {
        LuaString { Value: var id } when BossAttemptLimits.IsIdentifier(id) => id,
        LuaNumber { Integer: long id } when id is > 0 and <= int.MaxValue => id.ToString(CultureInfo.InvariantCulture),
        _ => null
    };

    static int? Count(LuaTable table, string key) => table.TryGetField(key, out var value) &&
        value is LuaNumber { Integer: long count } && count is >= 0 and <= BossAttemptLimits.MaxCount ? (int)count : null;

    static double? Seconds(LuaTable table, string key)
    {
        if (!table.TryGetField(key, out var value) || value is not LuaNumber number) return null;
        var seconds = number.Fractional ?? (double?)number.Integer;
        return seconds is > 0 and <= BossAttemptLimits.MaxSeconds ? seconds : null;
    }
}
