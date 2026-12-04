namespace ForeverAtlas.Connector;

internal static class Discovery
{
    internal static IEnumerable<DiscoveredInstall> Find(IEnumerable<string> configured)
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
                var accountRoot = Path.Combine(install, "WTF", "Account");
                if (!SafeDirectory(accountRoot)) continue;
                var accounts = Directories(accountRoot, 64).ToArray();
                var sources = accounts.SelectMany(account => new[] { "ForeverAtlas.lua", "AltsForever.lua" }
                    .Select(file => Path.Combine(account, "SavedVariables", file))).Where(SafeFile).ToArray();
                yield return new(install, accounts, sources);
            }
        }
    }

    static IEnumerable<string> Directories(string root, int limit)
    {
        try { return Directory.EnumerateDirectories(root).Take(limit).Where(SafeDirectory).ToArray(); }
        catch (UnauthorizedAccessException) { return []; }
        catch (IOException) { return []; }
    }

    static bool SafeDirectory(string path) => Safe(path, Directory.Exists);
    static bool SafeFile(string path) => Safe(path, File.Exists);

    static bool Safe(string path, Func<string, bool> exists)
    {
        try { LocalFiles.VerifyNoLinks(path); return exists(path); }
        catch (IOException) { return false; }
        catch (InvalidDataException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}

internal sealed record DiscoveredInstall(string Install, string[] Accounts, string[] Sources);
