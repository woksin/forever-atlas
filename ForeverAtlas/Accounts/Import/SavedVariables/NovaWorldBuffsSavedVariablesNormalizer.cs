using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

/// <summary>
/// Reads only the timer and character buff fields verified in the NovaWorldBuffs 3.51 source (docs/integrations/novaworldbuffs.md).
/// The file carries no usable version marker, so the layout is recognised by structure and the version is reported as unverified.
/// </summary>
public static class NovaWorldBuffsSavedVariablesNormalizer
{
    public const string SourceId = "nova-world-buffs";
    public const string Revision = "Wago release Ed2XnMx6 (NovaWorldBuffs 3.51)";

    // The writer creates the file from 2019 onwards; anything outside this range is not a timestamp it wrote.
    const long EarliestTimestamp = 1546300800;
    const long LatestTimestamp = 4102444800;
    const int MaximumBuckets = 64;
    const int MaximumLayersPerBucket = 64;
    const int MaximumLogRowsPerBucket = 100;

    static readonly (string Field, string Buff, string Event)[] _timerFields =
    [
        ("rendTimer", KnownWorldBuffs.Rend, "drop"),
        ("rendYell", KnownWorldBuffs.Rend, "yell"),
        ("onyTimer", KnownWorldBuffs.Onyxia, "drop"),
        ("onyYell", KnownWorldBuffs.Onyxia, "yell"),
        ("onyNpcDied", KnownWorldBuffs.Onyxia, "npc-killed"),
        ("nefTimer", KnownWorldBuffs.Nefarian, "drop"),
        ("nefYell", KnownWorldBuffs.Nefarian, "yell"),
        ("nefNpcDied", KnownWorldBuffs.Nefarian, "npc-killed"),
        ("zanTimer", KnownWorldBuffs.Zandalar, "drop"),
        ("zanYell", KnownWorldBuffs.Zandalar, "yell"),
        .. Enumerable.Range(1, 10).Select(spot => ($"flower{spot.ToString(CultureInfo.InvariantCulture)}", KnownWorldBuffs.Songflower, "picked"))
    ];

    static readonly Dictionary<string, (string Buff, string Event)> _logTypes = new(StringComparer.Ordinal)
    {
        ["r"] = (KnownWorldBuffs.Rend, "drop"),
        ["o"] = (KnownWorldBuffs.Onyxia, "drop"),
        ["n"] = (KnownWorldBuffs.Nefarian, "drop"),
        ["q"] = (KnownWorldBuffs.Rend, "hand-in")
    };

    // Onyxia and Nefarian give the same aura; the writer's type only says which it guessed.
    static readonly Dictionary<string, string> _buffTypes = new(StringComparer.Ordinal)
    {
        ["rend"] = KnownWorldBuffs.Rend,
        ["ony"] = KnownWorldBuffs.Dragonslayer,
        ["nef"] = KnownWorldBuffs.Dragonslayer,
        ["zan"] = KnownWorldBuffs.Zandalar,
        ["songflower"] = KnownWorldBuffs.Songflower,
        ["dmf"] = KnownWorldBuffs.Darkmoon,
        ["moxie"] = KnownWorldBuffs.DireMaul,
        ["ferocity"] = KnownWorldBuffs.DireMaul,
        ["savvy"] = KnownWorldBuffs.DireMaul
    };

    public static NormalizationResult Normalize(LuaValue root, Guid accountToken, string content)
    {
        if (accountToken == Guid.Empty)
            return new(null, [], ["Choose an opaque account token for this NovaWorldBuffs file. Reuse it for later imports of the same account."]);

        var warnings = new List<string>
        {
            "NovaWorldBuffs data is a past observation and may be stale. Timer times can come from other players through the addon's sync, " +
            "and the file does not say which addon version wrote it."
        };
        if (root is not LuaTable database || Field(database, "global") is not LuaTable global)
            return new(null, [], ["Expected a NovaWorldBuffs file (NWBdatabase.global)."]);

        try { return NormalizeBuckets(global, accountToken, content, warnings); }
        catch (InvalidSavedVariablesException error) { return new(null, warnings, [error.Message]); }
    }

    static NormalizationResult NormalizeBuckets(LuaTable global, Guid accountToken, string content, List<string> warnings)
    {
        var buckets = Buckets(global).Take(MaximumBuckets + 1).ToArray();
        if (buckets.Length > MaximumBuckets)
            return new(null, warnings, ["NovaWorldBuffs contains too many realm and faction groups."]);
        if (buckets.Length == 0)
            return new(null, [], ["Expected the NovaWorldBuffs 3.51 layout (NWBdatabase.global[realm][faction].myChars)."]);

        var characters = buckets.SelectMany(bucket => ReadCharacters(bucket.Realm, bucket.Faction, (LuaTable)Field(bucket.Data, "myChars")))
            .Take(201).OrderByDescending(character => character.ObservedAt).ToArray();
        var timers = buckets.SelectMany(bucket => ReadTimers(bucket.Realm, bucket.Faction, bucket.Data))
            .DistinctBy(timer => timer.RecordId).Take(ExportedWorldBuffTimers.MaximumEvents + 1)
            .OrderByDescending(timer => timer.OccurredAt).ToArray();
        if (characters.Length > 200 || timers.Length > ExportedWorldBuffTimers.MaximumEvents)
            return new(null, warnings, ["NovaWorldBuffs contains too many characters or distinct timer events."]);
        if (characters.Length == 0 && timers.Length == 0)
            return new(null, warnings, ["This NovaWorldBuffs file has no recorded world buff timers and no character with a recorded world buff."]);

        if (timers.Length > 0)
            warnings.Add($"{timers.Length.ToString(CultureInfo.InvariantCulture)} recorded world buff timer events will be imported for the account.");
        var token = accountToken.ToString("N");
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content)));
        var observedAt = characters.Select(character => character.ObservedAt).Concat(timers.Select(timer => timer.OccurredAt)).Max();
        return new(new(1, $"nwb:{token}:{digest}", $"nwb:{token}", token,
            new(SourceId, "unverified (3.51 layout)", 0), new("Unknown", GameRegion.Unknown, GameRuleset.Unknown, "Unknown"),
            observedAt, characters, WorldBuffTimers: timers.Length > 0 ? new(timers) : null), warnings, []);
    }

    internal static bool HasCharacterBuckets(LuaTable global) => Buckets(global).Any();

    static IEnumerable<(string Realm, string Faction, LuaTable Data)> Buckets(LuaTable global) => StringTables(global)
        .SelectMany(realm => StringTables(realm.Table).Select(faction => (Realm: realm.Key, Faction: faction.Key, Data: faction.Table)))
        .Where(bucket => Field(bucket.Data, "myChars") is LuaTable && Clean(bucket.Realm, 96) is not null && Clean(bucket.Faction, 32) is not null);

    static IEnumerable<ExportedCharacter> ReadCharacters(string realm, string faction, LuaTable characters)
    {
        foreach (var (name, character) in StringTables(characters))
        {
            // "lo" is rewritten every second the character is online, together with each buff's timeLeft.
            if (Clean(name, 128) is null || Timestamp(Field(character, "lo")) is not { } lastOnline ||
                Field(character, "buffs") is not LuaTable table) continue;
            var buffs = StringTables(table).Select(pair => ReadBuff(pair.Key, pair.Table)).OfType<ObservedWorldBuff>()
                .Take(ExportedWorldBuffs.MaximumBuffs + 1)
                .OrderBy(buff => buff.Kind, StringComparer.Ordinal).ThenBy(buff => buff.Name, StringComparer.Ordinal).ToArray();
            if (buffs.Length > ExportedWorldBuffs.MaximumBuffs)
                throw new InvalidSavedVariablesException("A NovaWorldBuffs character contains too many recorded buffs.");
            if (buffs.Length == 0) continue;

            var key = ForeverAtlasSavedVariablesNormalizer.SourceKeyFor(
                $"nwb:{realm.Length.ToString(CultureInfo.InvariantCulture)}:{realm}:{faction.Length.ToString(CultureInfo.InvariantCulture)}:{faction}:{name}");
            // Partial: the writer skips buffs it cannot read and tracks its own list, which is wider and narrower than ours.
            yield return new(key, name, null, null, null, null, lastOnline,
                new(WorldBuffs: new(ExportedWorldBuffs.CurrentVersion, SectionCompleteness.Partial, lastOnline, buffs)));
        }
    }

    static ObservedWorldBuff? ReadBuff(string name, LuaTable buff)
    {
        if (TrackedKind(buff) is not { } kind || Seconds(Field(buff, "timeLeft")) is not { } remaining ||
            remaining is < 1 or > ObservedWorldBuff.MaximumRemainingSeconds) return null;
        int? spellId = Field(buff, "spellID") is LuaNumber { Integer: { } id } && id is > 0 and <= int.MaxValue ? (int)id : null;
        // The table key is the client's localized spell name; the documented list wins when the spell id is in it.
        return (spellId is { } known ? KnownWorldBuffs.ForSpell(known, (int)remaining) : null)
            ?? new(spellId, kind, Clean(name, 96), (int)remaining);
    }

    static string? TrackedKind(LuaTable buff) =>
        Field(buff, "track") is LuaBoolean { Value: true } && Field(buff, "type") is LuaString { Value: var type }
            ? _buffTypes.GetValueOrDefault(type)
            : null;

    static IEnumerable<ObservedWorldBuffTimer> ReadTimers(string realm, string faction, LuaTable data) =>
        ReadFields(realm, faction, null, data).Concat(ReadLayers(realm, faction, data)).Concat(ReadLog(realm, faction, data));

    static IEnumerable<ObservedWorldBuffTimer> ReadLayers(string realm, string faction, LuaTable data)
    {
        if (Field(data, "layers") is not LuaTable storages) return [];
        var layers = storages.Entries.Select(entry => entry.Value).OfType<LuaTable>()
            .SelectMany(NumericEntries).Take(MaximumLayersPerBucket + 1).ToArray();
        if (layers.Length > MaximumLayersPerBucket)
            throw new InvalidSavedVariablesException("A NovaWorldBuffs realm and faction group contains too many layers.");
        return layers.SelectMany(layer => ReadFields(realm, faction, layer.Key, layer.Table));
    }

    // Each log entry also holds the name of the player who reported it. That name is never read.
    static IEnumerable<ObservedWorldBuffTimer> ReadLog(string realm, string faction, LuaTable data)
    {
        if (Field(data, "timerLog") is not LuaTable log) return [];
        var rows = log.Entries.Select(entry => entry.Value).OfType<LuaTable>().Take(MaximumLogRowsPerBucket + 1).ToArray();
        if (rows.Length > MaximumLogRowsPerBucket)
            throw new InvalidSavedVariablesException("A NovaWorldBuffs timer log contains too many rows.");
        return rows.Select(entry => ReadLogEntry(realm, faction, entry)).OfType<ObservedWorldBuffTimer>();
    }

    static ObservedWorldBuffTimer? ReadLogEntry(string realm, string faction, LuaTable entry)
    {
        if (Field(entry, "type") is not LuaString { Value: var type } || !_logTypes.TryGetValue(type, out var kind) ||
            Timestamp(Field(entry, "timestamp")) is not { } at) return null;
        long? layerId = Field(entry, "layerID") is LuaNumber { Integer: { } layer } && layer > 0 ? layer : null;
        return Timer(realm, faction, layerId, null, kind.Buff, kind.Event, at);
    }

    static IEnumerable<ObservedWorldBuffTimer> ReadFields(string realm, string faction, long? layerId, LuaTable table)
    {
        foreach (var (field, buff, @event) in _timerFields)
        {
            // Zero means the writer has no time for this event.
            if (Timestamp(Field(table, field)) is not { } at) continue;
            int? spot = buff == KnownWorldBuffs.Songflower ? int.Parse(field.AsSpan("flower".Length), CultureInfo.InvariantCulture) : null;
            yield return Timer(realm, faction, layerId, spot, buff, @event, at);
        }
    }

    static ObservedWorldBuffTimer Timer(string realm, string faction, long? layerId, int? spot, string buff, string @event, DateTimeOffset at)
    {
        // The same event can sit in a realm field, a layer field and the log; one key makes them one record.
        var fingerprint = FormattableString.Invariant(
            $"{realm.Length}:{realm}:{faction.Length}:{faction}:{layerId}:{spot}:{buff}:{@event}:{at.ToUnixTimeSeconds()}");
        var recordId = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint)));
        return new(recordId, buff, @event, at, realm, faction, layerId, spot);
    }

    static DateTimeOffset? Timestamp(LuaValue value) => Seconds(value) is { } seconds && seconds is >= EarliestTimestamp and <= LatestTimestamp
        ? DateTimeOffset.FromUnixTimeSeconds(seconds)
        : null;

    // The writer stores remaining durations as fractional seconds.
    static long? Seconds(LuaValue value) => value switch
    {
        LuaNumber { Integer: { } whole } => whole,
        LuaNumber { Fractional: { } fraction } when double.IsFinite(fraction) && Math.Abs(fraction) < LatestTimestamp => (long)Math.Floor(fraction),
        _ => null
    };

    static LuaValue Field(LuaTable table, string key) => table.TryGetField(key, out var value) ? value : LuaNil.Value;

    static IEnumerable<(string Key, LuaTable Table)> StringTables(LuaTable table) => table.Entries.Reverse()
        .DistinctBy(entry => entry.Key).Where(entry => entry.Key is LuaString && entry.Value is LuaTable)
        .Select(entry => (((LuaString)entry.Key).Value, (LuaTable)entry.Value));

    static IEnumerable<(long Key, LuaTable Table)> NumericEntries(LuaTable table) => table.Entries.Reverse()
        .DistinctBy(entry => entry.Key).Where(entry => entry.Key is LuaNumber { Integer: > 0 } && entry.Value is LuaTable)
        .Select(entry => (((LuaNumber)entry.Key).Integer!.Value, (LuaTable)entry.Value));

    static string? Clean(string? text, int max) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= max && !text.Any(character => char.IsControl(character) || character == '|') ? text : null;
}
