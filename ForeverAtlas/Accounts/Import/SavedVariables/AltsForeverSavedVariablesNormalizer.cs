using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

public static class AltsForeverSavedVariablesNormalizer
{
    public static NormalizationResult Normalize(LuaTable root, Guid accountToken, string snapshot)
    {
        if (accountToken == Guid.Empty)
        {
            return new(null, [], ["Choose an opaque account token for this Alts Forever file. Reuse it for later imports of the same account."]);
        }

        var version = Integer(root, "v");
        if (version is not (1 or 2) || Field(root, "chars") is not LuaTable characters)
        {
            return new(null, [], ["Unsupported Alts Forever SavedVariables shape. Expected AltsForeverDB v1 or v2 with a chars table."]);
        }

        if (characters.Entries.Count > 1000)
            return new(null, [], ["Alts Forever contains more character records than this adapter can safely process."]);

        var warnings = new List<string>
        {
            "Alts Forever does not record a client build or region here. Aggregate inventory and professions are partial; mail, cooldowns, recipe names and item modifiers are not imported.",
            "Alts Forever can include characters copied by its own cross-account sync. Import one authoritative copy of a character, not several synced files."
        };
        var sources = Fields(characters).Where(pair => pair.Key is LuaString && pair.Value is LuaTable)
            .Select(pair => ReadIdentity(((LuaString)pair.Key).Value, (LuaTable)pair.Value, version == 1)).ToArray();
        Dictionary<LuaValue, LuaValue> synced = Field(root, "syncWith") is LuaTable mirrors ? Fields(mirrors) : [];
        var local = sources.Where(source => synced.GetValueOrDefault(new LuaString(source.Key)) is not LuaBoolean { Value: true }).ToArray();
        if (local.Length != sources.Length)
        {
            warnings.Add("Skipped characters that Alts Forever marks as synced from elsewhere; import the original account's copy.");
        }

        var candidates = local.Where(source => !string.IsNullOrWhiteSpace(source.Name) && source.At.HasValue).ToArray();
        if (candidates.Length != local.Length || sources.Length != characters.Entries.Count)
        {
            warnings.Add("Skipped character entries without a usable identity or observation timestamp.");
        }

        var groups = candidates.GroupBy(source => source.Identity, StringComparer.OrdinalIgnoreCase).Take(201).ToArray();
        if (groups.Length is < 1 or > 200)
        {
            return new(null, warnings, ["Alts Forever must contain 1 to 200 distinct characters with observation timestamps."]);
        }

        if (groups.Length != candidates.Length)
        {
            warnings.Add("Duplicate character entries were suppressed; only the newest snapshot for each character was used.");
        }

        try
        {
            var rulesets = Field(root, "rulesets") as LuaTable;
            var normalized = groups.Select(group => ReadCharacter(group.OrderByDescending(source => source.At)
                .ThenBy(source => source.Key, StringComparer.Ordinal).First(), rulesets)).ToArray();
            var alias = $"alts-{accountToken:N}";
            var exportedAt = normalized.Max(character => character.ObservedAt);
            return new(new(1, $"{alias}:{Hash(snapshot)}", alias, alias,
                new("alts-forever", version == 1 ? "savedvariables-v1" : "savedvariables-v2", exportedAt.ToUnixTimeSeconds()),
                new("Forever", GameRegion.Unknown, GameRuleset.Unknown, "Unknown"), exportedAt, normalized), warnings, []);
        }
        catch (InvalidSavedVariablesException error)
        {
            return new(null, warnings, [error.Message]);
        }
    }

    static SourceCharacter ReadIdentity(string key, LuaTable fields, bool legacy)
    {
        var split = legacy ? key.LastIndexOf('-') : -1;
        var name = Text(fields, "name") ?? (split > 0 ? key[..split] : key);
        var realm = legacy ? null : Text(fields, "realm");
        // The name length keeps the name/realm boundary unambiguous in the v2 key.
        var identity = legacy ? name : FormattableString.Invariant($"{name.Length}:{name}{realm}");
        var stamps = new[] { Time(fields, "updated"), Time(fields, "seen"), Time(fields, "bankAt") };
        return new(key, name, realm, identity, stamps.Max(), fields);
    }

    static ExportedCharacter ReadCharacter(SourceCharacter source, LuaTable? rulesets)
    {
        var fields = source.Fields;
        var at = source.At!.Value;
        var session = Time(fields, "seen") is { } seen && Time(fields, "updated") is { } updated
            ? (seen > updated ? seen : updated)
            : Time(fields, "seen") ?? Time(fields, "updated");
        var faction = Text(fields, "faction") is "Alliance" or "Horde" ? Text(fields, "faction") : null;
        var money = Integer(fields, "money");
        var sections = new ExportedSections(
            Inventory(fields, "bags", session), Inventory(fields, "bank", Time(fields, "bankAt")),
            Equipment(fields, session), Professions(fields, session),
            money is >= 0 && session.HasValue ? new(SectionCompleteness.Complete, session, new Copper(money.Value)) : null);
        return new(Hash(source.Identity.ToUpperInvariant())[..32], source.Name, Text(fields, "class"), null, PositiveInt(fields, "level"), faction,
            at, sections, GameRegion.Unknown, ReadRuleset(source.Realm, rulesets));
    }

    static GameRuleset ReadRuleset(string? realm, LuaTable? rulesets) => (realm is null ? null : Text(rulesets, realm) ?? realm.ToLowerInvariant()) switch
    {
        "normal" or "pve" => "PvE",
        "pvp" => "PvP",
        "rp" => "RP",
        "rppvp" => "RP-PvP",
        "hardcore" => "Hardcore",
        _ => GameRuleset.Unknown
    };

    static ExportedInventory? Inventory(LuaTable fields, string container, DateTimeOffset? at)
    {
        var items = SectionFields(fields, container)
            .Where(pair => PositiveInt(pair.Key) is not null && PositiveInt(pair.Value) is not null)
            .Select(pair => new ObservedItem(PositiveInt(pair.Key)!.Value,
                FormattableString.Invariant($"{container}:aggregate:{PositiveInt(pair.Key)}"), PositiveInt(pair.Value)!.Value)).ToArray();
        return items.Length == 0 ? null : new(SectionCompleteness.Partial, at, items);
    }

    static ExportedEquipment? Equipment(LuaTable fields, DateTimeOffset? at)
    {
        var slots = SectionFields(fields, "gear").Select(pair => (Slot: PositiveInt(pair.Key), Item: ItemId(pair.Value)))
            .Where(entry => entry.Slot is <= 19 && entry.Item.HasValue)
            .Select(entry => new EquippedItem(entry.Slot!.Value, entry.Item!.Value)).ToArray();
        return slots.Length == 0 ? null : new(SectionCompleteness.Partial, at, slots);
    }

    static ExportedProfessions? Professions(LuaTable fields, DateTimeOffset? at)
    {
        Dictionary<LuaValue, LuaValue> maximums = Field(fields, "profMax") is LuaTable maxima ? Fields(maxima) : [];
        var skills = SectionFields(fields, "profs")
            .Where(pair => pair.Key is LuaString && PositiveInt(pair.Value) is not null)
            .Select(pair => new ObservedProfession(((LuaString)pair.Key).Value, PositiveInt(pair.Value)!.Value,
                PositiveInt(maximums.GetValueOrDefault(pair.Key)), [])).ToArray();
        return skills.Length == 0 ? null : new(SectionCompleteness.Partial, at, skills);
    }

    static int? ItemId(LuaValue value)
    {
        if (value is not LuaString link) return null;
        var start = link.Value.IndexOf("|Hitem:", StringComparison.Ordinal);
        if (start < 0) return null;
        var tail = link.Value.AsSpan(start + "|Hitem:".Length);
        var end = tail.IndexOfAny(':', '|');
        return end > 0 && int.TryParse(tail[..end], NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null;
    }

    static IEnumerable<KeyValuePair<LuaValue, LuaValue>> SectionFields(LuaTable fields, string key)
    {
        if (Field(fields, key) is not LuaTable table) return [];
        if (table.Entries.Count > 5000) throw new InvalidSavedVariablesException("An Alts Forever section exceeds the supported size.");
        return Fields(table);
    }

    static Dictionary<LuaValue, LuaValue> Fields(LuaTable table)
    {
        var fields = new Dictionary<LuaValue, LuaValue>();
        foreach (var (key, value) in table.Entries)
        {
            if (value is LuaNil) fields.Remove(key);
            else fields[key] = value;
        }
        return fields;
    }

    static LuaValue? Field(LuaTable? table, string key) => table is not null && table.TryGetField(key, out var value) ? value : null;
    static string? Text(LuaTable? table, string key) => Field(table, key) is LuaString { Value: var value } && !string.IsNullOrWhiteSpace(value) ? value : null;
    static long? Integer(LuaTable table, string key) => (Field(table, key) as LuaNumber)?.Integer;
    static int? PositiveInt(LuaTable? table, string key) => PositiveInt(Field(table, key));
    static int? PositiveInt(LuaValue? value) => value is LuaNumber { Integer: > 0 and <= int.MaxValue and var number } ? (int)number : null;
    static DateTimeOffset? Time(LuaTable table, string key) => Integer(table, key) is > 0 and <= 253402300799 and var seconds
        ? DateTimeOffset.FromUnixTimeSeconds(seconds) : null;
    static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    sealed record SourceCharacter(string Key, string Name, string? Realm, string Identity, DateTimeOffset? At, LuaTable Fields);
}
