using System.Security.Cryptography;
using System.Text;
using ForeverAtlas.Settings.MacroLibrary;

namespace ForeverAtlas.Connector;

/// <summary>The account path stays on this machine; only the independently chosen ID is sent.</summary>
internal sealed record MacroAccountSource(string Path, Guid SourceId)
{
    internal string Resolve(string install)
    {
        var relative = Path?.Replace('\\', '/') ?? string.Empty;
        if (SourceId == Guid.Empty || !IsAccountDirectory(relative))
            throw new InvalidDataException("Map a WTF/Account/<account> directory to a non-empty macro source ID.");
        return LocalFiles.Confined(install, relative);
    }

    static bool IsAccountDirectory(string relative) => relative.Split('/') is ["WTF", "Account", var account] &&
        !account.Equals("SavedVariables", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Reads only explicitly mapped macros-cache.txt files, without following links.</summary>
internal static class MacroLibraryScan
{
    internal const int MaximumFileBytes = 64 * 1024;

    internal static async Task<MacroLibraryReport> Read(ConnectorSettings settings, CancellationToken cancellationToken)
    {
        var sources = ResolveSources(settings, settings.AddonsInstallPath());
        var readings = new List<MacroLibraryReading>();
        foreach (var (directory, source) in sources)
            readings.Add(new(source, await ReadCache(directory, cancellationToken)));
        return new([.. readings]);
    }

    static Dictionary<string, MacroSourceKey> ResolveSources(ConnectorSettings settings, string install)
    {
        var accounts = settings.MacroAccountSources;
        var characters = settings.MacroCharacterSources;
        if (accounts is null || characters is null || !HasValidSources(accounts, characters))
            throw new InvalidDataException("Configure 1 to 16 macro cache directories.");

        var paths = new Dictionary<string, MacroSourceKey>(LocalFiles.PathComparer);
        foreach (var source in accounts)
            AddSource(source.Resolve(install), new(source.SourceId, true));
        foreach (var source in characters)
            AddSource(source.Resolve(install), new(source.CharacterId, false));
        return paths;

        void AddSource(string path, MacroSourceKey key)
        {
            if (paths.ContainsValue(key) || !paths.TryAdd(path, key))
                throw new InvalidDataException("Use a different directory and Atlas source ID for each macro cache.");
        }
    }

    static bool HasValidSources(MacroAccountSource[] accounts, CharacterSettingSource[] characters) =>
        (long)accounts.Length + characters.Length is >= 1 and <= MacroLibraryReport.MaximumSources &&
        accounts.All(source => source is not null) && characters.All(source => source is not null);

    static async Task<MacroLibraryVersion> ReadCache(string directory, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var path = LocalFiles.Confined(directory, "macros-cache.txt");
            await using var file = LocalFiles.OpenRead(path);
            if (!LocalFileHandle.HasSingleLink(file.SafeFileHandle)) return Unreadable();

            var modifiedAt = File.GetLastWriteTimeUtc(file.SafeFileHandle);
            var bytes = await LocalFiles.Read(file, MaximumFileBytes, cancellationToken);
            if (modifiedAt < DateTime.UnixEpoch || modifiedAt != File.GetLastWriteTimeUtc(file.SafeFileHandle)) return Unreadable();
            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            return Parse(bytes, modifiedAt, hash);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            return Unreadable();
        }
    }

    static MacroLibraryVersion Parse(byte[] bytes, DateTimeOffset modifiedAt, string hash)
    {
        try
        {
            var text = LocalFiles.Utf8.GetString(bytes);
            if (text.StartsWith('\uFEFF')) text = text[1..];
            if (MacroCacheParser.Parse(text) is { } entries)
            {
                var version = new MacroLibraryVersion(modifiedAt, hash, MacroCacheStatus.Readable, entries);
                if (version.IsValid()) return version;
            }
        }
        catch (DecoderFallbackException) { }
        return Unreadable(modifiedAt, hash);
    }

    static MacroLibraryVersion Unreadable(DateTimeOffset? time = null, string? hash = null) => new(time, hash, MacroCacheStatus.Unreadable, []);
}
