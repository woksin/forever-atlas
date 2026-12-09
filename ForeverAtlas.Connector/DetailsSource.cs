namespace ForeverAtlas.Connector;

internal sealed record DetailsSource(int Root, string Path, Guid CharacterId)
{
    internal const string FileName = "Details.lua";
    internal const int MaxSources = 16;
    internal const int MaxFileMiB = 8;
    internal const int MaxFileBytes = MaxFileMiB * 1024 * 1024;

    internal (string Path, DetailsOwner Owner) Resolve(string[] roots)
    {
        if (Root < 0 || Root >= roots.Length || CharacterId == Guid.Empty || string.IsNullOrWhiteSpace(Path))
            throw new InvalidDataException("Map a per-character Details! file under an approved WoW root to an Atlas character ID.");

        var parts = Path.Split('/', '\\');
        if (parts.Length < 7 || !parts[^7].Equals("WTF", StringComparison.OrdinalIgnoreCase) ||
            !parts[^6].Equals("Account", StringComparison.OrdinalIgnoreCase) ||
            parts[^4].Equals("SavedVariables", StringComparison.OrdinalIgnoreCase) ||
            !parts[^2].Equals("SavedVariables", StringComparison.OrdinalIgnoreCase) || parts[^1] != FileName)
            throw new InvalidDataException("Choose Details.lua in the character's SavedVariables directory, not the account directory.");

        var path = LocalFiles.Confined(roots[Root], string.Join(System.IO.Path.DirectorySeparatorChar, parts));
        return (path, new(parts[^3], parts[^4]));
    }
}

internal sealed record DetailsOwner(string Name, string Realm)
{
    readonly string _fullName = Name + "-" + string.Concat(Realm.Where(character => character != '-' && !char.IsWhiteSpace(character)));

    internal bool MatchesActor(string? name) => string.Equals(name, _fullName, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, Name, StringComparison.OrdinalIgnoreCase);
}
