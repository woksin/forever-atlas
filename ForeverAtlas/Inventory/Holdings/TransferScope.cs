using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Inventory.Holdings;

internal static class TransferScope
{
    public static string? FactionBlocker(string? from, string? to) =>
        from is not ("Horde" or "Alliance") || to is not ("Horde" or "Alliance")
            ? "The faction of one character is unknown; check that a transfer is possible."
            : from != to ? "The characters are in different factions; a direct transfer may not be possible." : null;

    public static IEnumerable<string> Blockers(CharacterDetail from, CharacterDetail to)
    {
        if (FactionBlocker(from.Faction, to.Faction) is { } faction) yield return faction;
        foreach (var (field, source, recipient) in new (string Field, string? Source, string? Recipient)[]
        {
            ("account alias", from.AccountAlias?.Value, to.AccountAlias?.Value),
            ("region", from.Region.Value, to.Region.Value),
            ("ruleset", from.Ruleset.Value, to.Ruleset.Value)
        })
        {
            if (IsUnknown(source) || IsUnknown(recipient)) yield return $"Unknown {field}.";
            else if (source != recipient) yield return $"Different {field}.";
        }
    }

    static bool IsUnknown(string? value) => string.IsNullOrWhiteSpace(value) || string.Equals(value, "Unknown", StringComparison.OrdinalIgnoreCase);
}
