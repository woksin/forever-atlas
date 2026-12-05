using System.Security.Cryptography;

namespace ForeverAtlas.Connector;

internal sealed record WtfBackupSettings
{
    public string? Directory { get; init; }
    public ApprovedFolder? Install { get; init; }
    public string? Account { get; init; }
    public int Keep { get; init; } = 5;
}

internal sealed class WtfBackupException(string message) : Exception(message);

internal sealed class WtfBackupPaths(string accountDirectory, string scope)
{
    const int MaxScannedEntries = 12_000;
    internal const int MaxRelativePath = 512;

    // Be conservative on case-insensitive and Unicode-normalizing filesystems.
    internal static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;

    internal string Scope => scope;

    internal static string Vault(ConnectorSettings settings)
    {
        if (settings.WtfBackup is not { Directory: { } directory, Keep: >= 1 and <= 30 } || settings.WowRoots.Length == 0)
            throw new WtfBackupException("Configure wtfBackup.directory, at least one WoW root, and keep between 1 and 30 backups.");

        var vault = AbsoluteDirectory(directory);
        foreach (var configuredRoot in settings.WowRoots)
        {
            var root = AbsoluteDirectory(configuredRoot);
            if (ContainsDirectory(root, vault) || ContainsDirectory(vault, root))
                throw new WtfBackupException("The backup directory must be separate from every configured WoW root.");
        }
        if (!Directory.Exists(vault))
            throw new WtfBackupException("Create the private backup directory before running this command.");
        return vault;
    }

    internal static WtfBackupPaths ForAccount(ConnectorSettings settings)
    {
        if (settings.WtfBackup is not { Install: { Path: not null } install, Account: { } account } || !PathPart(account))
            throw new WtfBackupException("Configure one WoW install and its exact WTF account folder in wtfBackup.");
        if (install.Root < 0 || install.Root >= settings.WowRoots.Length)
            throw new WtfBackupException("The install root index must identify a configured WoW root.");

        var root = AbsoluteDirectory(settings.WowRoots[install.Root]);
        var installPath = InstallPath(root, install.Path);
        var accountPath = LocalFiles.Confined(installPath, $"WTF/Account/{account}");
        if (!Directory.Exists(accountPath))
            throw new WtfBackupException("The configured WTF account folder does not exist.");
        VerifyWindowsSpelling(accountPath);
        var scope = Convert.ToHexString(SHA256.HashData(LocalFiles.Utf8.GetBytes($"{root}\0{installPath}\0{account}")));
        return new(accountPath, scope);
    }

    static string InstallPath(string root, string configuredPath)
    {
        var relative = configuredPath.Replace('\\', '/');
        if (relative.Length == 0) return root;
        if (!relative.Split('/').All(PathPart))
            throw new WtfBackupException("The approved install path must be relative to the configured WoW root.");
        return LocalFiles.Confined(root, relative);
    }

    internal IEnumerable<string> Discover(bool includeSettings, CancellationToken cancellationToken)
    {
        var remaining = MaxScannedEntries;
        IEnumerable<string> Entries(string directory)
        {
            LocalFiles.VerifyNoLinks(directory);
            foreach (var path in Directory.EnumerateFileSystemEntries(directory))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (--remaining < 0) throw new WtfBackupException("The WTF scan exceeds 12,000 directory entries.");
                LocalFiles.VerifyNoLinks(path);
                yield return path;
            }
        }

        foreach (var path in FilesAt("", includeSettings, Entries)) yield return path;
        foreach (var realm in Entries(accountDirectory).Where(IsRealmDirectory))
        {
            foreach (var character in Entries(realm).Where(Directory.Exists))
            {
                var prefix = $"{Path.GetFileName(realm)}/{Path.GetFileName(character)}/";
                foreach (var path in FilesAt(prefix, includeSettings, Entries)) yield return path;
            }
        }
    }

    internal string Target(string relative)
    {
        if (!IsAllowed(relative)) throw new WtfBackupException("A path is outside the supported WTF file layouts.");
        var path = LocalFiles.Confined(accountDirectory, relative);
        if (!Directory.Exists(accountDirectory)) throw new WtfBackupException("The configured WTF account folder is no longer available.");
        for (var parent = Path.GetDirectoryName(path); parent is not null && !LocalFiles.PathComparer.Equals(parent, accountDirectory); parent = Path.GetDirectoryName(parent))
        {
            if (Attributes(parent) is { } attributes && !attributes.HasFlag(FileAttributes.Directory))
                throw new WtfBackupException("A WTF parent path is not a directory.");
        }
        VerifyWindowsSpelling(path);
        return path;
    }

    internal static bool IsAllowed(string? path)
    {
        if (path is not { Length: > 0 and <= MaxRelativePath }) return false;
        var parts = path.Split('/');
        if (!parts.All(PathPart)) return false;
        return parts switch
        {
            ["SavedVariables", var file] => IsLua(file),
            [var realm, _, "SavedVariables", var file] => IsRealm(realm) && IsLua(file),
            [var file] => IsSettings(file),
            [var realm, _, var file] => IsRealm(realm) && IsSettings(file),
            _ => false
        };
    }

    internal static bool PathPart(string part) => part.Length is > 0 and <= 255 && part is not ("." or "..") &&
        !part.EndsWith('.') && !part.EndsWith(' ') && !part.Any(value => char.IsControl(value) || value is '/' or '\\' or ':' or '*' or '?' or '"' or '<' or '>' or '|');

    internal static bool IsSavedVariablesFor(string path, string addon) =>
        Names.Equals(Path.GetFileName(path), $"{addon}.lua");

    internal static bool ExistingFile(string path)
    {
        LocalFiles.VerifyNoLinks(path);
        if (Attributes(path) is not { } attributes) return false;
        if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint | FileAttributes.Device)) != 0)
            throw new WtfBackupException("Expected a regular file, not a directory, link or device.");
        return true;
    }

    IEnumerable<string> FilesAt(string prefix, bool includeSettings, Func<string, IEnumerable<string>> entries)
    {
        if (includeSettings)
            foreach (var path in SettingsAt(prefix)) yield return path;

        var saved = LocalFiles.Confined(accountDirectory, prefix + "SavedVariables");
        if (Attributes(saved) is not { } attributes) yield break;
        if (!attributes.HasFlag(FileAttributes.Directory)) throw new WtfBackupException("SavedVariables is not a directory.");
        foreach (var name in entries(saved).Select(Path.GetFileName).Where(IsLua))
            yield return prefix + "SavedVariables/" + name;
    }

    IEnumerable<string> SettingsAt(string prefix)
    {
        foreach (var file in new[] { "config-cache.wtf", "AddOns.txt" })
            if (ExistingFile(Target(prefix + file))) yield return prefix + file;
    }

    static bool IsRealmDirectory(string path) => IsRealm(Path.GetFileName(path)) && Directory.Exists(path);
    static bool IsRealm(string name) => !Names.Equals(name, "SavedVariables");
    static bool IsLua(string? name) => name is { Length: > 4 } && name.EndsWith(".lua", StringComparison.OrdinalIgnoreCase);
    static bool IsSettings(string name) => name is "config-cache.wtf" or "AddOns.txt";

    static string AbsoluteDirectory(string path)
    {
        if (!Path.IsPathFullyQualified(path)) throw new WtfBackupException("Use an absolute directory path for WoW and backups.");
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (OperatingSystem.IsWindows() && Path.GetPathRoot(full)?.Length != 3)
            throw new WtfBackupException("Use local drive paths for WoW and the backup directory.");
        LocalFiles.VerifyNoLinks(full);
        VerifyWindowsSpelling(full);
        return full;
    }

    static bool ContainsDirectory(string parent, string child) => Names.Equals(parent.Normalize(), child.Normalize()) ||
        child.Normalize().StartsWith(Path.EndsInDirectorySeparator(parent) ? parent.Normalize() : parent.Normalize() + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);

    static void VerifyWindowsSpelling(string path)
    {
        if (!OperatingSystem.IsWindows()) return;
        // A DOS short-name alias could otherwise bypass the lexical overlap check or name a target twice.
        for (var entry = path; Path.GetDirectoryName(entry) is { } parent; entry = parent)
        {
            if (Attributes(entry) is null) continue;
            var name = Path.GetFileName(entry);
            if (!Directory.EnumerateFileSystemEntries(parent, name).Any(match => Names.Equals(Path.GetFileName(match), name)))
                throw new WtfBackupException("Use the full names of directories and files, not Windows short-name aliases.");
        }
    }

    static FileAttributes? Attributes(string path)
    {
        try { return File.GetAttributes(path); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }
}
