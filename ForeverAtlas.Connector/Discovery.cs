using System.Runtime.CompilerServices;

namespace ForeverAtlas.Connector;

internal static class Discovery
{
    internal static async IAsyncEnumerable<DiscoveredInstall> Find(IEnumerable<string> configured,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string[] defaults = OperatingSystem.IsWindows()
            ? new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) }
            : OperatingSystem.IsMacOS() ? ["/Applications", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Applications")] : [];
        var roots = configured.Concat(defaults.Where(path => path.Length > 0).Select(path => Path.Combine(path, "World of Warcraft")));
        foreach (var root in roots.Distinct(LocalFiles.PathComparer))
        {
            if (!SafeDirectory(root)) continue;
            foreach (var install in new[] { root }.Concat(Directories(root, 32)))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var accountRoot = Path.Combine(install, "WTF", "Account");
                var hasAccounts = SafeDirectory(accountRoot);
                if (!hasAccounts && !SafeDirectory(Path.Combine(install, "Interface"))) continue;
                string[] accounts = hasAccounts ? Directories(accountRoot, 64).ToArray() : [];
                // Syndicator.lua and BagSync.lua are listed so they can be found, but they are not sync sources: their import needs the character choices made in the app.
                var sources = accounts.SelectMany(account => new[] { "ForeverAtlas.lua", "AltsForever.lua", "Syndicator.lua", "BagSync.lua", AuctionatorSource.FileName }
                    .Select(file => Path.Combine(account, "SavedVariables", file)))
                    .Concat(CharacterCandidates(accounts)).Where(SafeFile).ToArray();
                var atlas = await ReadAddon(install, "ForeverAtlas", cancellationToken);
                var alts = await ReadAddon(install, "AltsForever", cancellationToken);
                var syndicator = await ReadAddon(install, "Syndicator", cancellationToken);
                var bagSync = await ReadAddon(install, "BagSync", cancellationToken);
                yield return new(install, accounts, sources, [atlas, alts, syndicator, bagSync]);
            }
        }
    }

    static IEnumerable<string> CharacterCandidates(IEnumerable<string> accounts) => accounts
        .SelectMany(account => Directories(account, 32))
        .Where(realm => !string.Equals(Path.GetFileName(realm), "SavedVariables", StringComparison.OrdinalIgnoreCase))
        .SelectMany(realm => Directories(realm, 64))
        .Take(128)
        .SelectMany(character => new[] { BossStatsSource.DbmFile, BossStatsSource.BigWigsFile, DetailsSource.FileName }
            .Select(file => Path.Combine(character, "SavedVariables", file)));

    static async Task<DiscoveredAddon> ReadAddon(string install, string name, CancellationToken cancellationToken)
    {
        try
        {
            var path = LocalFiles.Confined(install, $"Interface/AddOns/{name}/{name}.toc");
            if (!File.Exists(path)) return new(name, null, "manifest missing");
            var text = LocalFiles.Utf8.GetString(await LocalFiles.Read(path, 64 * 1024, cancellationToken)).TrimStart('\uFEFF');
            const string prefix = "## Version:";
            var entry = text.Split('\n').Select(line => line.TrimStart()).FirstOrDefault(line => line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            var version = entry is null ? null : entry[prefix.Length..].Trim();
            var safeVersion = version is { Length: > 0 and <= 40 } && version.All(value => char.IsAsciiLetterOrDigit(value) || value is '.' or '-' or '_' or '+')
                ? version : null;
            return new(name, safeVersion, (name, safeVersion) is ("AltsForever", "1.16.0") or ("Syndicator", "294") or ("BagSync", "20.52") ? "source shape verified" : "version unverified");
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            return new(name, null, "manifest unreadable");
        }
    }

    static IEnumerable<string> Directories(string root, int limit)
    {
        try { return Directory.EnumerateDirectories(root).Take(limit).Where(SafeDirectory).ToArray(); }
        catch (UnauthorizedAccessException) { return []; }
        catch (IOException) { return []; }
    }

    internal static bool SafeDirectory(string path) => Safe(path, Directory.Exists);
    static bool SafeFile(string path) => Safe(path, File.Exists);

    static bool Safe(string path, Func<string, bool> exists)
    {
        try { LocalFiles.VerifyNoLinks(path); return exists(path); }
        catch (IOException) { return false; }
        catch (InvalidDataException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}

internal sealed record DiscoveredInstall(string Install, string[] Accounts, string[] Sources, DiscoveredAddon[] Addons);
internal sealed record DiscoveredAddon(string Name, string? Version, string Compatibility);
