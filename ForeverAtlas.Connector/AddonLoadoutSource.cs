using ForeverAtlas.Settings.Addons.Loadout;

namespace ForeverAtlas.Connector;

/// <summary>Explicit local mapping from a character's AddOns.txt under the approved install to an Atlas character ID.</summary>
internal sealed record AddonLoadoutSource(string Path, Guid CharacterId)
{
    internal string Resolve(string install)
    {
        var relative = Path?.Replace('\\', '/') ?? string.Empty;
        if (CharacterId == Guid.Empty || !IsCharacterList(relative))
            throw new InvalidDataException("Map a character's WTF/Account/<account>/<realm>/<character>/AddOns.txt to an Atlas character ID.");
        return LocalFiles.Confined(install, relative);
    }

    static bool IsCharacterList(string path) => path.Split('/') is ["WTF", "Account", _, var realm, _, "AddOns.txt"] &&
        !realm.Equals("SavedVariables", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Reads character state and TOC versions only. Game paths and unrelated source text never leave the Connector.</summary>
internal static class AddonLoadoutScan
{
    internal const int MaximumListBytes = 32 * 1024;
    const int MaximumProbes = 1000;

    internal static async Task<AddonLoadoutReport> Read(ConnectorSettings settings, CancellationToken cancellationToken)
    {
        var install = settings.AddonsInstallPath();
        var paths = ResolveCharacterLists(settings.AddonLoadoutSources, install);
        var lists = new List<CharacterAddonList>();
        foreach (var (path, id) in paths.OrderBy(pair => pair.Value))
            lists.Add(await ReadList(path, id, cancellationToken));
        var installed = await ReadInstalled(LocalFiles.Confined(install, "Interface/AddOns"), cancellationToken);
        var report = new AddonLoadoutReport(installed, [.. lists]);
        if (!report.IsValid()) throw new InvalidDataException("The add-on load-out exceeds the supported limits.");
        return report;
    }

    static Dictionary<string, Guid> ResolveCharacterLists(AddonLoadoutSource[] sources, string install)
    {
        if (sources is not { Length: > 0 and <= AddonLoadoutReport.MaximumCharacters })
            throw new InvalidDataException("Configure one add-on list per character, up to 16 characters.");
        if (sources.Any(source => source is null) || sources.DistinctBy(source => source.CharacterId).Count() != sources.Length)
            throw new InvalidDataException("Configure one add-on list per character, up to 16 characters.");
        return sources.ToDictionary(source => source.Resolve(install), source => source.CharacterId, LocalFiles.PathComparer);
    }

    internal static async Task<CharacterAddonList> ReadList(string path, Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var (text, modifiedAt) = await ReadText(path, MaximumListBytes, cancellationToken);
            var (addons, malformed) = ParseList(text);
            return new(id, modifiedAt, malformed, addons);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            return new(id, null, 0, []);
        }
    }

    internal static (ReportedAddonState[] Addons, int MalformedLines) ParseList(string text)
    {
        using var lines = new StringReader(text.TrimStart('\uFEFF'));
        var parsed = ReadLines(lines).Where(line => !string.IsNullOrWhiteSpace(line)).Select(ParseLine).ToArray();
        // Discard all entries of a duplicated name; none provides reliable evidence of the state.
        var addons = parsed.OfType<ReportedAddonState>().GroupBy(addon => addon.Addon, AddonLoadoutReport.Names)
            .Where(matches => matches.Count() == 1).Select(matches => matches.First())
            .OrderBy(addon => addon.Addon, AddonLoadoutReport.Names).ToArray();
        return (addons, parsed.Length - addons.Length);
    }

    static IEnumerable<string> ReadLines(StringReader lines)
    {
        var visited = 0;
        while (lines.ReadLine() is { } line)
        {
            if (++visited > AddonLoadoutReport.MaximumLines) throw new InvalidDataException("The add-on list has too many lines.");
            yield return line;
        }
    }

    static ReportedAddonState? ParseLine(string line)
    {
        var separator = line.IndexOf(':');
        if (separator < 0) return null;
        var name = line[..separator].Trim();
        if (!AddonLoadoutReport.ValidName(name)) return null;
        var state = line[(separator + 1)..].Trim();
        if (state.Equals("enabled", StringComparison.OrdinalIgnoreCase)) return new(name, true);
        return state.Equals("disabled", StringComparison.OrdinalIgnoreCase) ? new(name, false) : null;
    }

    static async Task<InstalledLoadoutAddon[]> ReadInstalled(string directory, CancellationToken cancellationToken)
    {
        var names = new HashSet<string>(AddonLoadoutReport.Names);
        foreach (var name in FindInstalledFolders(directory, cancellationToken))
            if (!names.Add(name) || names.Count > AddonLoadoutReport.MaximumInstalled)
                throw new InvalidDataException("Too many or ambiguous installed add-on folders.");

        var addons = new List<InstalledLoadoutAddon>();
        foreach (var name in names.Order(AddonLoadoutReport.Names))
            addons.Add(await ReadToc(directory, name, cancellationToken));
        return [.. addons];
    }

    static IEnumerable<string> FindInstalledFolders(string directory, CancellationToken cancellationToken)
    {
        var visited = 0;
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory, "*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false }))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (++visited > MaximumProbes) throw new InvalidDataException("Too many entries to verify the installed add-ons.");
            var name = Path.GetFileName(entry);
            if (!AddonLoadoutReport.ValidName(name)) continue;
            var path = LocalFiles.Confined(directory, name);
            if (File.GetAttributes(path).HasFlag(FileAttributes.Directory)) yield return name;
        }
    }

    static async Task<InstalledLoadoutAddon> ReadToc(string directory, string name, CancellationToken cancellationToken)
    {
        foreach (var suffix in AddonInventory.TocSuffixes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var path = LocalFiles.Confined(directory, $"{name}/{name}{suffix}.toc");
                var (text, modifiedAt) = await ReadText(path, AddonInventory.MaximumTocBytes, cancellationToken);
                return new(name, ParseVersion(text), modifiedAt);
            }
            catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException) { }
            catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error)) { break; }
        }
        return new(name, null, null);
    }

    internal static string? ParseVersion(string text)
    {
        using var lines = new StringReader(text.TrimStart('\uFEFF'));
        for (var i = 0; i < AddonLoadoutReport.MaximumLines && lines.ReadLine() is { } line; i++)
        {
            var header = line.Trim();
            const string prefix = "## Version:";
            if (!header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            var version = header[prefix.Length..].Trim();
            return AddonLoadoutReport.ValidVersion(version) ? version : null;
        }
        return null;
    }

    static async Task<(string Text, DateTimeOffset ModifiedAt)> ReadText(string path, int limit, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await using var file = LocalFiles.OpenRead(path);
        var modifiedAt = File.GetLastWriteTimeUtc(file.SafeFileHandle);
        var bytes = await LocalFiles.Read(file, limit, cancellationToken);
        if (modifiedAt < DateTime.UnixEpoch || modifiedAt != File.GetLastWriteTimeUtc(file.SafeFileHandle))
            throw new InvalidDataException("The add-on metadata file changed during reading.");
        return (LocalFiles.Utf8.GetString(bytes), modifiedAt);
    }
}
