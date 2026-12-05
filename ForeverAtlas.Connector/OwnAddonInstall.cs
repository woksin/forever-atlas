using System.Globalization;
using ForeverAtlas.Settings.Addons.Report;

namespace ForeverAtlas.Connector;

/// <summary>Checks fixed Atlas paths in approved installs. Reports codes only; never opens SavedVariables.</summary>
internal sealed class OwnAddonInstall(CancellationToken cancellationToken)
{
    const int MaximumAccounts = 16;
    static readonly string[] _otherFlavors = ["_retail_", "_classic_", "_classic_era_", "_classic_ptr_", "_ptr_", "_beta_"];
    static readonly string[] _foreverFlavors = ["_forever_", "_camelot_"];
    int _tocBytes;
    readonly Dictionary<string, string?> _copies = new(LocalFiles.PathComparer);
    readonly HashSet<string> _issues = new(StringComparer.Ordinal);

    internal static async Task<string[]> Check(ConnectorSettings settings, string install, CancellationToken cancellationToken) =>
        await new OwnAddonInstall(cancellationToken).Scan(install, settings.WowRoots);

    async Task<string[]> Scan(string selected, string[] roots)
    {
        await Inspect(selected, primary: true);
        foreach (var install in roots.SelectMany(CandidateInstalls).Distinct(LocalFiles.PathComparer))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!LocalFiles.PathComparer.Equals(install, selected)) await Inspect(install, primary: false);
        }
        if (_copies.Count > 1) _issues.Add(_copies.Values.OfType<string>().Distinct(StringComparer.Ordinal).Skip(1).Any()
            ? "duplicates-different-versions" : "duplicates");
        return _issues.Order(StringComparer.Ordinal).ToArray();
    }

    IEnumerable<string> CandidateInstalls(string root) =>
        new[] { Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)) }
            .Concat(_foreverFlavors.Concat(_otherFlavors).Select(flavor => Under(root, flavor)).OfType<string>());

    async Task Inspect(string install, bool primary)
    {
        var folder = Under(install, "Interface/AddOns/ForeverAtlas");
        var manifest = await ReadManifest(folder);
        var nested = await ReadManifest(Under(folder, "ForeverAtlas"));
        if (nested) _issues.Add("nested-folder");
        var wrongFlavor = WrongFlavor(install);
        if (wrongFlavor && (primary || manifest || nested)) _issues.Add("wrong-game-folder");
        if (primary && !manifest && !nested) NoteMissingManifest(folder);

        var accounts = Accounts(Under(install, "WTF/Account"));
        foreach (var account in accounts) await InspectAccountCopies(account);
        if (primary && manifest && !wrongFlavor) NoteMissingSavedVariables(accounts);
    }

    static bool WrongFlavor(string install)
    {
        var name = Path.GetFileName(install).Trim('_');
        return _otherFlavors.Any(flavor => flavor.Trim('_').Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    void NoteMissingManifest(string? folder)
    {
        var folderExists = folder is not null && IsDirectory(folder);
        if (!_issues.Contains("scan-incomplete")) _issues.Add(folderExists ? "toc-missing" : "not-installed");
    }

    void NoteMissingSavedVariables(string[] accounts)
    {
        var written = accounts.Select(account => Under(account, "SavedVariables/ForeverAtlas.lua")).OfType<string>().Any(IsFile);
        if (!written && !_issues.Contains("scan-incomplete")) _issues.Add("no-saved-variables");
    }

    async Task InspectAccountCopies(string account)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // WTF files are not loaded as addons. Count misplaced TOCs, not the account's SavedVariables.
        foreach (var placement in new[] { "ForeverAtlas", "AddOns/ForeverAtlas", "Interface/AddOns/ForeverAtlas" })
        {
            if (await ReadManifest(Under(account, placement))) _issues.Add("account-folder-copy");
        }
    }

    async Task<bool> ReadManifest(string? folder)
    {
        if (folder is null || !IsDirectory(folder)) return false;
        if (_copies.ContainsKey(folder)) return true;
        var file = AddonInventory.TocSuffixes.Select(suffix => Under(folder, $"ForeverAtlas{suffix}.toc"))
            .OfType<string>().FirstOrDefault(IsFile);
        if (file is null) return false;
        _copies.Add(folder, await ReadVersion(file));
        return true;
    }

    async Task<string?> ReadVersion(string file)
    {
        try
        {
            // File lengths enforce the scan budget and exclude zero-length placeholders and pipes.
            var bytes = new FileInfo(file).Length;
            if (bytes is > 0 and <= AddonInventory.MaximumTocBytes && _tocBytes <= AddonInventory.MaximumTotalTocBytes - bytes)
            {
                _tocBytes += (int)bytes;
                return AddonInventory.ParseToc(Path.GetFileName(Path.GetDirectoryName(file)) ?? string.Empty, LocalFiles.Utf8.GetString(
                    await LocalFiles.Read(file, AddonInventory.MaximumTocBytes, cancellationToken))).Version;
            }
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error)) { }
        _issues.Add("scan-incomplete");
        return null;
    }

    string[] Accounts(string? path)
    {
        if (path is null || !IsDirectory(path)) return [];
        try
        {
            var directories = Directory.EnumerateDirectories(path).Take(MaximumAccounts + 1).ToArray();
            if (directories.Length > MaximumAccounts) _issues.Add("scan-incomplete");
            return directories.Take(MaximumAccounts).Select(directory => Under(path, Path.GetFileName(directory)))
                .OfType<string>().ToArray();
        }
        catch (Exception error) when (Errors.IsExpected(error)) { _issues.Add("scan-incomplete"); return []; }
    }

    string? Under(string? root, string path)
    {
        if (root is null) return null;
        try { return LocalFiles.Confined(root, path); }
        catch (Exception error) when (Errors.IsExpected(error)) { _issues.Add("scan-incomplete"); return null; }
    }

    bool IsDirectory(string path) => Attributes(path) is { } attributes && (attributes & FileAttributes.Directory) != 0;
    bool IsFile(string path) => Attributes(path) is { } attributes && (attributes & (FileAttributes.Directory | FileAttributes.Device)) == 0;

    FileAttributes? Attributes(string path)
    {
        try
        {
            LocalFiles.VerifyNoLinks(path);
            return File.GetAttributes(path);
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { return null; }
        catch (Exception error) when (Errors.IsExpected(error)) { _issues.Add("scan-incomplete"); return null; }
    }

    internal static void Print(string[] issues)
    {
        var norwegian = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "nb" or "no";
        foreach (var issue in OwnInstallIssue.Describe(issues) ?? [])
            ConnectorLog.Write($"  Forever Atlas: {(norwegian ? issue.Nb : issue.En)}");
    }
}
