namespace ForeverAtlas.Accounts.Import.LootAddons;

/// <summary>Looks up recipients among the selected workspace's known characters; ineligible characters cannot receive evidence.</summary>
internal sealed class LootAddonRoster(IEnumerable<LootAddonCharacter> characters)
{
    readonly IReadOnlyDictionary<string, CharacterId> _qualified = Unique(characters.Where(character => !character.IsLinked), QualifiedName);
    readonly IReadOnlyDictionary<string, CharacterId> _short = Unique(characters, character => character.Name);

    internal CharacterId? QualifiedOwner(string? name, string? fallbackRealm = null) =>
        QualifiedKey(name, fallbackRealm) is { } key ? _qualified.GetValueOrDefault(key) : null;

    internal static string? QualifiedKey(string? name, string? fallbackRealm = null)
    {
        if (name is not { Length: > 0 and <= 160 }) return null;
        var separator = name.IndexOf('-');
        if (separator == 0) return null;
        var (shortName, realm) = separator < 0 ? (name, fallbackRealm) : (name[..separator], name[(separator + 1)..]);
        return QualifiedName(shortName, realm);
    }

    internal CharacterId? ReserveOwner(string? name) => name is { Length: > 0 and <= 160 } && !name.Contains('-')
        ? _short.GetValueOrDefault(name)
        : QualifiedOwner(name);

    static Dictionary<string, CharacterId> Unique(IEnumerable<LootAddonCharacter> roster, Func<LootAddonCharacter, string?> identity) =>
        roster.Select(character => (Character: character, Key: identity(character)))
            .Where(row => !string.IsNullOrWhiteSpace(row.Key))
            .GroupBy(row => row.Key!, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() == 1)
            .Select(group => group.Single())
            .Where(row => !row.Character.IsRetired && !row.Character.IsLinked)
            .ToDictionary(row => row.Key!, row => row.Character.Id, StringComparer.OrdinalIgnoreCase);

    static string? QualifiedName(LootAddonCharacter character) => QualifiedName(character.Name, character.Realm);

    static string? QualifiedName(string name, string? realm) =>
        string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(realm) || realm.Equals("Unknown", StringComparison.OrdinalIgnoreCase)
            ? null
            : $"{name}-{string.Concat(realm.Where(character => !char.IsWhiteSpace(character)))}";
}

internal sealed record LootAddonCharacter(CharacterId Id, string Name, string? Realm, bool IsRetired = false, bool IsLinked = false);
