using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Characters.Performance;

namespace ForeverAtlas.Connector;

internal static class DetailsFile
{
    // Details includes nested spell/target tables. Bound this source separately; do not change parser defaults.
    static readonly LuaParseLimits _limits = new(DetailsSource.MaxFileBytes, MaxDepth: 24, MaxStringBytes: 8 * 1024,
        MaxEntries: 240_000, MaxEntriesPerTable: 16_384) { MaxNodes = 480_001 };

    // Combat-log flags for affiliation MINE and object type PLAYER. The name alone is insufficient.
    const long AffiliationMask = 0xf;
    const long ObjectTypeMask = 0xfc00;
    const long Mine = 0x1;
    const long Player = 0x400;

    internal static PerformanceRow[]? Read(string text, DetailsOwner owner, DateTimeOffset fileModifiedAt)
    {
        var parsed = LuaDataParser.Parse(text, _limits);
        if (parsed.Values?.GetValueOrDefault("_detalhes_database") is not LuaTable database ||
            Table(Table(database, "tabela_historico"), "tabelas") is not { } history) return null;

        // No actor, death recap, target or spell table escapes this local normalization step.
        return [.. ArrayTables(history).Select(segment => ReadSegment(segment, owner, fileModifiedAt)).OfType<PerformanceRow>()
            .DistinctBy(row => (row.EncounterId, row.EndedAt)).OrderByDescending(row => row.EndedAt)
            .ThenBy(row => row.EncounterId).Take(PerformanceLimits.MaxRows)];
    }

    static PerformanceRow? ReadSegment(LuaTable segment, DetailsOwner owner, DateTimeOffset fileModifiedAt)
    {
        var boss = Table(segment, "is_boss");
        var name = Text(boss, "name");
        var id = Number(Field(boss, "id"));
        var ended = Number(Field(segment, "timeEnd"));
        var duration = Number(Field(segment, "end_time")) - Number(Field(segment, "start_time"));
        if (id is not double encounterId || encounterId is not (> 0 and <= PerformanceLimits.MaxEncounterId) || encounterId != Math.Truncate(encounterId) ||
            !PerformanceLimits.ValidEncounterName(name) || ended is not double unixEnd || unixEnd is not (> 0 and <= 253402300799) ||
            unixEnd != Math.Truncate(unixEnd) || duration is not double seconds ||
            seconds is not (>= (double)PerformanceLimits.MinDuration and <= (double)PerformanceLimits.MaxDuration)) return null;

        var damageActors = Table(At(segment, 1) as LuaTable, "_ActorTable");
        var damage = OwnActor(damageActors, owner);
        var healing = OwnActor(Table(At(segment, 2) as LuaTable, "_ActorTable"), owner);
        if (damage is null && healing is null) return null;
        if (damage is not null && healing is not null && Text(damage, "serial") != Text(healing, "serial")) return null;

        var row = new PerformanceRow((int)encounterId, name!, DateTimeOffset.FromUnixTimeSeconds((long)unixEnd),
            Math.Round((decimal)seconds, 3), Total(damage, "total"), Total(healing, "total"), Total(damage, "damage_taken"),
            Deaths(segment, damageActors, damage));
        return PerformanceLimits.ValidRow(row, fileModifiedAt) ? row : null;
    }

    static LuaTable? OwnActor(LuaTable? actors, DetailsOwner owner)
    {
        var matches = ArrayTables(actors).Where(actor => owner.MatchesActor(Text(actor, "nome")) &&
            Text(actor, "serial") is { } guid && guid.StartsWith("Player-", StringComparison.Ordinal) &&
            Field(actor, "flag_original") is LuaNumber { Integer: long flags } && flags is > 0 and <= uint.MaxValue &&
            (flags & AffiliationMask) == Mine && (flags & ObjectTypeMask) == Player).Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }

    static int? Deaths(LuaTable segment, LuaTable? damageActors, LuaTable? damage)
    {
        // Death records carry only an actor label. Require a unique corresponding damage actor
        // before counting deaths; never retain death details.
        var name = Text(damage, "nome");
        if (name is null || ArrayTables(damageActors).Count(actor =>
            string.Equals(Text(actor, "nome"), name, StringComparison.OrdinalIgnoreCase)) != 1) return null;
        if (Table(segment, "last_events_tables") is not { } deaths) return null;
        var count = ArrayTables(deaths).Count(death => Field(death, "dead") is LuaBoolean { Value: true } &&
            At(death, 3) is LuaString actor && string.Equals(actor.Value, name, StringComparison.OrdinalIgnoreCase));
        return count <= PerformanceLimits.MaxDeaths ? count : null;
    }

    static decimal? Total(LuaTable? actor, string field) =>
        Number(Field(actor, field)) is double total && total is >= 0 and <= (double)PerformanceLimits.MaxTotal ? (decimal)total : null;

    static LuaValue? Field(LuaTable? table, string name) => table is not null && table.TryGetField(name, out var value) ? value : null;
    static LuaTable? Table(LuaTable? table, string name) => Field(table, name) as LuaTable;
    static string? Text(LuaTable? table, string name) => (Field(table, name) as LuaString)?.Value;
    static double? Number(LuaValue? value) => value is LuaNumber number ? (double?)number.Integer ?? number.Fractional : null;

    // Like Lua, take the last binding for repeated literal numeric keys.
    static LuaValue? At(LuaTable table, int key) => table.Entries.LastOrDefault(entry => Number(entry.Key) == key).Value;
    static IEnumerable<LuaTable> ArrayTables(LuaTable? table) => table is null ? [] : table.Entries.Reverse()
        .Where(entry => Number(entry.Key) is double index && index is > 0 and <= int.MaxValue && index == Math.Truncate(index))
        .DistinctBy(entry => Number(entry.Key)).Select(entry => entry.Value).OfType<LuaTable>();
}
