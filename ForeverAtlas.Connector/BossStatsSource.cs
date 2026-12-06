using ForeverAtlas.Agenda.Lockouts.BossAttempts;

namespace ForeverAtlas.Connector;

internal sealed record BossStatsSource(int Root, string Path, Guid CharacterId)
{
    internal const string DbmFile = "DBM-StatsDB.lua";
    internal const string BigWigsFile = "BigWigs.lua";

    internal static string? AddonFor(string fileName) => fileName switch
    {
        DbmFile => BossAttemptLimits.Dbm,
        BigWigsFile => BossAttemptLimits.BigWigs,
        _ => null
    };

    internal (string Path, string Addon) Resolve(string[] roots)
    {
        if (Root < 0 || Root >= roots.Length || CharacterId == Guid.Empty || string.IsNullOrWhiteSpace(Path))
            throw new InvalidDataException("Map a per-character boss-mod file under an approved WoW root to an Atlas character ID.");

        var parts = Path.Split('/', '\\');
        if (parts.Length < 7 || !parts[^7].Equals("WTF", StringComparison.OrdinalIgnoreCase) ||
            !parts[^6].Equals("Account", StringComparison.OrdinalIgnoreCase) ||
            parts[^4].Equals("SavedVariables", StringComparison.OrdinalIgnoreCase) ||
            !parts[^2].Equals("SavedVariables", StringComparison.OrdinalIgnoreCase) || AddonFor(parts[^1]) is not { } addon)
            throw new InvalidDataException("Choose an allow-listed DBM or BigWigs file from the character's SavedVariables directory, not the account directory.");

        return (LocalFiles.Confined(roots[Root], string.Join(System.IO.Path.DirectorySeparatorChar, parts)), addon);
    }
}
