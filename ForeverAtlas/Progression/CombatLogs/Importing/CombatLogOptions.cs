using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Progression.CombatLogs.Importing;

internal enum UseTrigger { Cast, Aura }

internal sealed record ConsumableRule(int ItemId, UseTrigger Trigger);

internal sealed record CombatLogOptions(int Year, TimeSpan Offset, Dictionary<int, ConsumableRule> Rules)
{
    const int MaximumRules = 32;
    const int MaximumRuleBytes = 1024;

    internal static CombatLogOptions? Read(IHeaderDictionary headers)
    {
        if (!int.TryParse(headers["X-Combat-Log-Year"].ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var year) || year is < 2004 or > 9998 ||
            !int.TryParse(headers["X-Combat-Log-Offset"].ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var offset) || offset is < -840 or > 840)
            return null;
        var raw = headers["X-Combat-Log-Rules"].ToString();
        if (raw.Length > MaximumRuleBytes) return null;
        Dictionary<int, ConsumableRule> rules = [];
        foreach (var row in raw.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var fields = row.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length != 3 || rules.Count == MaximumRules ||
                !int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out var spellId) || spellId <= 0 ||
                !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var itemId) || itemId <= 0 ||
                fields[2] is not ("cast" or "aura") || !rules.TryAdd(spellId, new(itemId, fields[2] == "cast" ? UseTrigger.Cast : UseTrigger.Aura)))
                return null;
        }
        return new(year, TimeSpan.FromMinutes(offset), rules);
    }

    internal static Dictionary<string, CharacterId> Roster(IEnumerable<CharacterDetail> characters) => characters
        .Where(character => !character.IsDemo && character.RetiredAt is null)
        .Select(character => (FullName: QualifiedName(character), character.Id))
        .Where(character => character.FullName is not null)
        .GroupBy(character => character.FullName!, StringComparer.OrdinalIgnoreCase)
        .Where(group => group.Count() == 1)
        .ToDictionary(group => group.Key, group => group.Single().Id, StringComparer.OrdinalIgnoreCase);

    static string? QualifiedName(CharacterDetail character)
    {
        if (character.ClientBuild is not { Completeness: not SectionCompleteness.Unknown } build) return null;
        var realm = KnownRealm(build.NormalizedRealm) ?? KnownRealm(build.Realm);
        return realm is null || string.IsNullOrWhiteSpace(character.Name.Value) ? null : $"{character.Name.Value}-{realm}";
    }

    static string? KnownRealm(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Equals("unknown", StringComparison.OrdinalIgnoreCase)) return null;
        return string.Concat(value.Where(character => !char.IsWhiteSpace(character)));
    }
}
