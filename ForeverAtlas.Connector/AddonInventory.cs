using System.Text.RegularExpressions;

namespace ForeverAtlas.Connector;

internal sealed record AddonReport(int Schema, DateTimeOffset GeneratedAt, bool Truncated, int AccountCount, AddonEntry[] Addons, string[]? OwnInstallIssues = null);

internal sealed record AddonEntry(string Folder, string? Title, string? Version, string? Author, string TocStatus, int[] Interfaces,
    string[] SavedVariables, string[] SavedVariablesPerCharacter, AddonFile[] Files,
    string[]? RequiredDependencies, string[]? OptionalDependencies, DateTimeOffset? NewestFileAt);

internal sealed record AddonFile(string Name, string Scope, string Account, DateTimeOffset LastWrite, long SizeBytes, int FileCount);

/// <summary>
/// Scans the approved install folder for addon TOC metadata and SavedVariables file timestamps. It reads only the
/// TOC header fields it needs, never SavedVariables content, and reports no paths and no account, realm or
/// character names: account folders become "Account 1", "Account 2" in sorted order.
/// </summary>
internal static partial class AddonInventory
{
    internal const int MaximumFolders = 300;
    internal const int MaximumTocBytes = 32 * 1024;
    internal const int MaximumTotalTocBytes = 2 * 1024 * 1024;
    internal const int MaximumAccounts = 16;
    internal const int MaximumRealms = 64;
    internal const int MaximumCharacters = 128;
    internal const int MaximumFileProbes = 4000;
    internal const int MaximumNames = 32;
    internal const int MaximumFilesPerAddon = 64;
    const int MaximumAddonEntries = 20_000;
    const int MaximumAddonDepth = 12;
    const int EnumerationLimit = 1000;

    // Authors of Forever builds use a Camelot suffix; which TOC the client prefers is unverified, so try each in order.
    internal static readonly string[] TocSuffixes = ["_Camelot", "-Camelot", "_Forever", string.Empty];

    [GeneratedRegex(@"^[A-Za-z0-9_][A-Za-z0-9_.\- ]{0,63}$")]
    private static partial Regex FolderName();

    [GeneratedRegex(@"^[A-Za-z0-9_][A-Za-z0-9_.\-]{0,63}$")]
    private static partial Regex DependencyName();

    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_]{0,63}$")]
    private static partial Regex VariableName();

    [GeneratedRegex(@"\|c[0-9a-fA-F]{8}|\|r|\|T.*?\|t|\|H.*?\|h|\|h", RegexOptions.Singleline)]
    private static partial Regex GameMarkup();

    [GeneratedRegex(@"[/\\~]|\.\.|^[A-Za-z]:")]
    private static partial Regex PathLike();

    internal static async Task<AddonReport> Scan(ConnectorSettings settings, CancellationToken cancellationToken)
    {
        var install = settings.AddonsInstallPath();
        var ownInstallIssues = await OwnAddonInstall.Check(settings, install, cancellationToken);
        if (!Discovery.SafeDirectory(Path.Combine(install, "Interface", "AddOns")))
            return new(2, DateTimeOffset.UtcNow, true, 0, [], OwnInstallIssues: ownInstallIssues);

        var addonsDirectory = LocalFiles.Confined(install, "Interface/AddOns");
        var walk = new Walk(install);
        var (names, truncated) = FindAddonFolders(addonsDirectory, cancellationToken);
        var tocs = new List<Toc>();
        foreach (var name in names.Take(MaximumFolders))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try { tocs.Add(await walk.ReadToc(addonsDirectory, name, cancellationToken)); }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error)) { truncated = true; }
        }

        var accounts = walk.Accounts();
        var characters = walk.CharacterDirectories(tocs.Any(toc => toc.PerCharacter.Length > 0) ? accounts : []);
        var addons = tocs.Select(toc => new AddonEntry(toc.Folder, toc.Title, toc.Version, toc.Author, toc.Status, toc.Interfaces, toc.Variables,
            toc.PerCharacter, walk.Files(accounts, characters, toc.Variables, toc.PerCharacter).Take(MaximumFilesPerAddon).ToArray(),
            toc.Required, toc.Optional, walk.NewestFile(addonsDirectory, toc.Folder, cancellationToken))).ToArray();
        return new(2, DateTimeOffset.UtcNow, truncated || walk.OverBudget, accounts.Length, addons, OwnInstallIssues: ownInstallIssues);
    }

    static (string[] Names, bool Truncated) FindAddonFolders(string directory, CancellationToken cancellationToken)
    {
        var names = new List<string>();
        var visited = 0;
        var truncated = false;
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (visited++ >= EnumerationLimit) return (Sorted(names), true);
            var name = Path.GetFileName(entry);
            if (!FolderName().IsMatch(name)) continue;
            var attributes = File.GetAttributes(entry);
            if ((attributes & FileAttributes.ReparsePoint) != 0) truncated = true;
            else if ((attributes & FileAttributes.Directory) != 0) names.Add(name);
        }
        return (Sorted(names), truncated || names.Count > MaximumFolders);

        static string[] Sorted(List<string> folders) => folders.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    internal static Toc ParseToc(string folder, string text)
    {
        string? title = null, version = null, author = null;
        var interfaces = new List<int>();
        var variables = new List<string>();
        var perCharacter = new List<string>();
        var required = new List<string>();
        var optional = new List<string>();
        foreach (var raw in text.TrimStart('\uFEFF').Split('\n'))
        {
            var line = raw.Trim();
            if (!line.StartsWith("##", StringComparison.Ordinal)) continue;
            var separator = line.IndexOf(':');
            if (separator < 0) continue;
            var key = line[2..separator].Trim();
            var value = line[(separator + 1)..].Trim();
            if (key.Equals("Title", StringComparison.OrdinalIgnoreCase)) title ??= SafeText(value, 80);
            else if (key.Equals("Version", StringComparison.OrdinalIgnoreCase)) version ??= SafeText(value, 40);
            else if (key.Equals("Author", StringComparison.OrdinalIgnoreCase)) author ??= SafeText(value, 60);
            else if (key.Equals("Interface", StringComparison.OrdinalIgnoreCase) || key.Equals("Interface-Camelot", StringComparison.OrdinalIgnoreCase))
                interfaces.AddRange(value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                    .Select(part => int.TryParse(part, out var number) && number is > 0 and <= 999_999 ? number : 0).Where(number => number > 0));
            else if (key.Equals("Dependencies", StringComparison.OrdinalIgnoreCase) || key.Equals("RequiredDeps", StringComparison.OrdinalIgnoreCase))
                required.AddRange(Dependencies(value));
            else if (key.Equals("OptionalDeps", StringComparison.OrdinalIgnoreCase)) optional.AddRange(Dependencies(value));
            else if (key.Equals("SavedVariables", StringComparison.OrdinalIgnoreCase)) variables.AddRange(Variables(value));
            else if (key.Equals("SavedVariablesPerCharacter", StringComparison.OrdinalIgnoreCase)) perCharacter.AddRange(Variables(value));
        }
        return new(folder, title, version, author, "read", interfaces.Distinct().Take(8).ToArray(), variables.Distinct().Take(MaximumNames).ToArray(),
            perCharacter.Distinct().Take(MaximumNames).ToArray(), DistinctDependencies(required), DistinctDependencies(optional));
    }

    /// <summary>Game markup and control characters removed; text that looks like a path is dropped.</summary>
    internal static string? SafeText(string? value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var text = new string(GameMarkup().Replace(value, string.Empty).Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (text.Length == 0 || PathLike().IsMatch(text)) return null;
        return text.Length > maximumLength ? text[..maximumLength] : text;
    }

    static IEnumerable<string> Dependencies(string value) => value.Split([',', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries);

    static string[]? DistinctDependencies(IEnumerable<string> names) => names.All(name => DependencyName().IsMatch(name) && !PathLike().IsMatch(name))
        ? names.Distinct(StringComparer.OrdinalIgnoreCase).Take(MaximumNames + 1).ToArray() : null;

    static IEnumerable<string> Variables(string value) => value.Split([',', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries).Where(VariableName().IsMatch);

    static string[] Names(string directory, int limit)
    {
        try { return Directory.EnumerateDirectories(directory).Take(limit).Select(path => Path.GetFileName(path)).ToArray(); }
        catch (UnauthorizedAccessException) { return []; }
        catch (IOException) { return []; }
    }

    internal sealed record Toc(string Folder, string? Title, string? Version, string? Author, string Status, int[] Interfaces, string[] Variables, string[] PerCharacter,
        string[]? Required, string[]? Optional)
    {
        internal static Toc Unread(string folder, string status) => new(folder, null, null, null, status, [], [], [], null, null);
    }

    sealed class Walk(string install)
    {
        int _tocBytes;
        int _probes;
        int _addonEntries;

        public bool OverBudget { get; private set; }

        public async Task<Toc> ReadToc(string addonsDirectory, string name, CancellationToken cancellationToken)
        {
            // Confined also rejects a link at the folder or any parent; such a folder is skipped, not followed.
            if (!Directory.Exists(LocalFiles.Confined(addonsDirectory, name))) throw new InvalidDataException("Not a directory.");
            foreach (var suffix in TocSuffixes)
            {
                try
                {
                    var path = LocalFiles.Confined(addonsDirectory, $"{name}/{name}{suffix}.toc");
                    var info = new FileInfo(path);
                    if (!info.Exists) continue;
                    if ((info.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Device)) != 0) return Toc.Unread(name, "unreadable");
                    var length = info.Length;
                    if (length == 0) return ParseToc(name, string.Empty);
                    if (length > MaximumTocBytes) return Toc.Unread(name, "oversized");
                    if (_tocBytes + length > MaximumTotalTocBytes)
                    {
                        OverBudget = true;
                        return Toc.Unread(name, "unreadable");
                    }
                    _tocBytes += (int)length;
                    var toc = ParseToc(name, LocalFiles.Utf8.GetString(await LocalFiles.Read(path, (int)length, cancellationToken)));
                    if (toc.Required is { Length: > MaximumNames } || toc.Optional is { Length: > MaximumNames }) OverBudget = true;
                    return toc with
                    {
                        Required = toc.Required is { Length: <= MaximumNames } ? toc.Required : null,
                        Optional = toc.Optional is { Length: <= MaximumNames } ? toc.Optional : null,
                    };
                }
                catch (Exception error) when (!cancellationToken.IsCancellationRequested && error is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
                {
                    return Toc.Unread(name, "unreadable");
                }
            }
            return Toc.Unread(name, "missing");
        }

        /// <summary>Newest modification time of ordinary files only. No file is opened for this walk.</summary>
        public DateTimeOffset? NewestFile(string addonsDirectory, string name, CancellationToken cancellationToken)
        {
            try
            {
                var newest = NewestInDirectory(LocalFiles.Confined(addonsDirectory, name), 0, cancellationToken);
                return newest > DateTimeOffset.UnixEpoch ? newest : null;
            }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
            {
                OverBudget = true;
                return null;
            }
        }

        DateTimeOffset NewestInDirectory(string directory, int depth, CancellationToken cancellationToken)
        {
            LocalFiles.VerifyNoLinks(directory);
            var newest = DateTimeOffset.UnixEpoch;
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (_addonEntries >= MaximumAddonEntries || depth >= MaximumAddonDepth)
                    throw new InvalidDataException("Addon metadata scan limit reached.");
                _addonEntries++;
                var attributes = File.GetAttributes(entry);
                if ((attributes & (FileAttributes.ReparsePoint | FileAttributes.Device)) != 0) continue;
                var at = (attributes & FileAttributes.Directory) != 0
                    ? NewestInDirectory(entry, depth + 1, cancellationToken)
                    : new DateTimeOffset(File.GetLastWriteTimeUtc(entry));
                if (at > newest) newest = at;
            }
            return newest;
        }

        /// <summary>The account folders in sorted order with their alias. The folder name is never reported.</summary>
        public (string Alias, string Directory)[] Accounts()
        {
            try
            {
                var root = LocalFiles.Confined(install, "WTF/Account");
                if (!Discovery.SafeDirectory(root)) return [];
                return Names(root, MaximumAccounts + 1).Where(name => name.Length > 0).OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                    .Take(MaximumAccounts).Select(name => Safe(root, name)).OfType<string>()
                    .Select((directory, index) => ($"Account {index + 1}", directory)).ToArray();
            }
            catch (InvalidDataException) { return []; }
        }

        /// <summary>Per-character SavedVariables directories by account alias. Realm and character names are never reported.</summary>
        public ILookup<string, string> CharacterDirectories((string Alias, string Directory)[] accounts) => accounts.SelectMany(account =>
            Names(account.Directory, MaximumRealms + 1).Take(MaximumRealms).Where(realm => !realm.Equals("SavedVariables", StringComparison.OrdinalIgnoreCase))
                .Select(realm => Safe(account.Directory, realm)).OfType<string>()
                .SelectMany(realm => Names(realm, MaximumCharacters + 1).Take(MaximumCharacters).Select(character => Safe(realm, character))
                    .OfType<string>().Select(character => (account.Alias, Directory: Path.Combine(character, "SavedVariables")))))
            .ToLookup(pair => pair.Alias, pair => pair.Directory);

        public IEnumerable<AddonFile> Files((string Alias, string Directory)[] accounts, ILookup<string, string> characters, string[] variables, string[] perCharacter)
        {
            foreach (var account in accounts)
            {
                foreach (var name in variables)
                    if (Stat(Path.Combine(account.Directory, "SavedVariables"), name) is { } file)
                        yield return new(name, "account", account.Alias, file.LastWriteTimeUtc, file.Length, 1);
                foreach (var name in perCharacter)
                {
                    var found = characters[account.Alias].Select(directory => Stat(directory, name)).OfType<FileInfo>().ToArray();
                    if (found.Length > 0)
                        yield return new(name, "character", account.Alias, found.Max(file => file.LastWriteTimeUtc), found.Sum(file => file.Length), found.Length);
                }
            }
        }

        static string? Safe(string parent, string name)
        {
            try
            {
                var path = LocalFiles.Confined(parent, name);
                return Discovery.SafeDirectory(path) ? path : null;
            }
            catch (InvalidDataException) { return null; }
        }

        /// <summary>Size and timestamp only. The file is never opened.</summary>
        FileInfo? Stat(string directory, string name)
        {
            if (_probes >= MaximumFileProbes)
            {
                OverBudget = true;
                return null;
            }
            _probes++;
            try
            {
                var path = Path.Combine(directory, $"{name}.lua");
                LocalFiles.VerifyNoLinks(path);
                var file = new FileInfo(path);
                return file.Exists ? file : null;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException) { return null; }
        }
    }
}
