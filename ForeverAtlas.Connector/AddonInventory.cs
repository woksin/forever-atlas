using System.Text.RegularExpressions;

namespace ForeverAtlas.Connector;

internal sealed record AddonReport(int Schema, DateTimeOffset GeneratedAt, bool Truncated, int AccountCount, AddonEntry[] Addons, string[]? OwnInstallIssues = null);

internal sealed record AddonEntry(string Folder, string? Title, string? Version, string? Author, string TocStatus, int[] Interfaces,
    string[] SavedVariables, string[] SavedVariablesPerCharacter, AddonFile[] Files);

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
    const int EnumerationLimit = 1000;

    // Authors of Forever builds use a Camelot suffix; which TOC the client prefers is unverified, so try each in order.
    internal static readonly string[] TocSuffixes = ["_Camelot", "-Camelot", "_Forever", string.Empty];

    [GeneratedRegex(@"^[A-Za-z0-9_][A-Za-z0-9_.\- ]{0,63}$")]
    private static partial Regex FolderName();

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
            return new(1, DateTimeOffset.UtcNow, true, 0, [], OwnInstallIssues: ownInstallIssues);

        var addonsDirectory = LocalFiles.Confined(install, "Interface/AddOns");
        var walk = new Walk(install);
        var names = Names(addonsDirectory, EnumerationLimit).Where(FolderName().IsMatch)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray();
        var truncated = names.Length > MaximumFolders;
        var tocs = new List<Toc>();
        foreach (var name in names.Take(MaximumFolders))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try { tocs.Add(await walk.ReadToc(addonsDirectory, name, cancellationToken)); }
            catch (InvalidDataException) { }
        }

        var accounts = walk.Accounts();
        var characters = walk.CharacterDirectories(tocs.Any(toc => toc.PerCharacter.Length > 0) ? accounts : []);
        var addons = tocs.Select(toc => new AddonEntry(toc.Folder, toc.Title, toc.Version, toc.Author, toc.Status, toc.Interfaces, toc.Variables,
            toc.PerCharacter, walk.Files(accounts, characters, toc.Variables, toc.PerCharacter).Take(MaximumFilesPerAddon).ToArray())).ToArray();
        return new(1, DateTimeOffset.UtcNow, truncated || walk.OverBudget, accounts.Length, addons, OwnInstallIssues: ownInstallIssues);
    }

    internal static (string? Title, string? Version, string? Author, int[] Interfaces, string[] Variables, string[] PerCharacter) ParseToc(string text)
    {
        string? title = null, version = null, author = null;
        var interfaces = new List<int>();
        var variables = new List<string>();
        var perCharacter = new List<string>();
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
            else if (key.Equals("SavedVariables", StringComparison.OrdinalIgnoreCase)) variables.AddRange(Variables(value));
            else if (key.Equals("SavedVariablesPerCharacter", StringComparison.OrdinalIgnoreCase)) perCharacter.AddRange(Variables(value));
        }
        return (title, version, author, interfaces.Distinct().Take(8).ToArray(), variables.Distinct().Take(MaximumNames).ToArray(),
            perCharacter.Distinct().Take(MaximumNames).ToArray());
    }

    /// <summary>Game markup and control characters removed; text that looks like a path is dropped.</summary>
    internal static string? SafeText(string? value, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var text = new string(GameMarkup().Replace(value, string.Empty).Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (text.Length == 0 || PathLike().IsMatch(text)) return null;
        return text.Length > maximumLength ? text[..maximumLength] : text;
    }

    static IEnumerable<string> Variables(string value) => value.Split([',', ' ', '\t'], StringSplitOptions.RemoveEmptyEntries).Where(VariableName().IsMatch);

    static string[] Names(string directory, int limit)
    {
        try { return Directory.EnumerateDirectories(directory).Take(limit).Select(path => Path.GetFileName(path)).ToArray(); }
        catch (UnauthorizedAccessException) { return []; }
        catch (IOException) { return []; }
    }

    sealed record Toc(string Folder, string? Title, string? Version, string? Author, string Status, int[] Interfaces, string[] Variables, string[] PerCharacter)
    {
        internal static Toc Unread(string folder, string status) => new(folder, null, null, null, status, [], [], []);
    }

    sealed class Walk(string install)
    {
        int _tocBytes;
        int _probes;

        public bool OverBudget { get; private set; }

        public async Task<Toc> ReadToc(string addonsDirectory, string name, CancellationToken cancellationToken)
        {
            // Confined also rejects a link at the folder or any parent; such a folder is skipped, not followed.
            if (!Directory.Exists(LocalFiles.Confined(addonsDirectory, name))) throw new InvalidDataException("Not a directory.");
            foreach (var suffix in TocSuffixes)
            {
                var path = LocalFiles.Confined(addonsDirectory, $"{name}/{name}{suffix}.toc");
                try
                {
                    var info = new FileInfo(path);
                    if (!info.Exists) continue;
                    if (info.Length > MaximumTocBytes) return Toc.Unread(name, "oversized");
                    if (_tocBytes + info.Length > MaximumTotalTocBytes)
                    {
                        OverBudget = true;
                        return Toc.Unread(name, "unreadable");
                    }
                    _tocBytes += (int)info.Length;
                    var toc = ParseToc(LocalFiles.Utf8.GetString(await LocalFiles.Read(path, MaximumTocBytes, cancellationToken)));
                    return new(name, toc.Title, toc.Version, toc.Author, "read", toc.Interfaces, toc.Variables, toc.PerCharacter);
                }
                catch (Exception error) when (!cancellationToken.IsCancellationRequested && error is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
                {
                    return Toc.Unread(name, "unreadable");
                }
            }
            return Toc.Unread(name, "missing");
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
