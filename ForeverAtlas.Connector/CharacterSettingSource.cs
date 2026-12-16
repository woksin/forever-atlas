using ForeverAtlas.Settings.SettingDrift;

namespace ForeverAtlas.Connector;

/// <summary>Explicit local mapping from a character directory in the approved install to an Atlas character ID.</summary>
internal sealed record CharacterSettingSource(string Path, Guid CharacterId)
{
    internal string Resolve(string install)
    {
        var relative = Path?.Replace('\\', '/') ?? string.Empty;
        if (CharacterId == Guid.Empty || !IsCharacterDirectory(relative))
            throw new InvalidDataException("Map a WTF/Account/<account>/<realm>/<character> directory to an Atlas character ID.");
        return LocalFiles.Confined(install, relative);
    }

    static bool IsCharacterDirectory(string relative) => relative.Split('/') is ["WTF", "Account", _, var realm, _] &&
        !realm.Equals("SavedVariables", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Reads only the two character cache files. Unrecognised lines contribute only to the skipped count.</summary>
internal static class CharacterSettingScan
{
    internal const int MaximumFileBytes = 32 * 1024;

    enum CacheKind { Bindings, Config }

    internal static async Task<SettingDriftReport> Read(ConnectorSettings settings, CancellationToken cancellationToken)
    {
        var install = settings.AddonsInstallPath();
        var paths = ResolveSources(settings.CharacterSettingSources, install);
        var readings = new List<CharacterSettingReading>();
        foreach (var (directory, id) in paths.OrderBy(pair => pair.Value))
        {
            var bindings = await ReadCache(directory, CacheKind.Bindings, cancellationToken);
            var config = await ReadCache(directory, CacheKind.Config, cancellationToken);
            readings.Add(new(id, bindings, config));
        }
        return new([.. readings]);
    }

    static Dictionary<string, Guid> ResolveSources(CharacterSettingSource[] sources, string install)
    {
        if (sources is not { Length: > 0 and <= SettingDriftReport.MaximumCharacters } || sources.Any(source => source is null))
            throw new InvalidDataException("Configure 1 to 16 character settings directories.");
        if (sources.DistinctBy(source => source.CharacterId).Count() != sources.Length)
            throw new InvalidDataException("Configure only one settings directory per character.");
        var paths = new Dictionary<string, Guid>(LocalFiles.PathComparer);
        foreach (var source in sources)
            if (!paths.TryAdd(source.Resolve(install), source.CharacterId))
                throw new InvalidDataException("Use a different character settings directory for each character.");
        return paths;
    }

    static async Task<CharacterSettingCache?> ReadCache(string directory, CacheKind kind, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var path = LocalFiles.Confined(directory, kind == CacheKind.Bindings ? "bindings-cache.wtf" : "config-cache.wtf");
            await using var file = LocalFiles.OpenRead(path);
            return LocalFileHandle.HasSingleLink(file.SafeFileHandle)
                ? await ReadCacheContents(file, kind, cancellationToken)
                : null;
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested && Errors.IsExpected(error))
        {
            return null;
        }
    }

    static async Task<CharacterSettingCache> ReadCacheContents(FileStream file, CacheKind kind, CancellationToken cancellationToken)
    {
        var modifiedAt = File.GetLastWriteTimeUtc(file.SafeFileHandle);
        var bytes = await LocalFiles.Read(file, MaximumFileBytes, cancellationToken);
        if (modifiedAt < DateTime.UnixEpoch || modifiedAt != File.GetLastWriteTimeUtc(file.SafeFileHandle))
            throw new InvalidDataException("The character cache changed during reading.");
        var (entries, skipped) = Parse(LocalFiles.Utf8.GetString(bytes), kind);
        return new(modifiedAt, skipped, entries);
    }

    static (CharacterSettingValue[] Entries, int SkippedLines) Parse(string text, CacheKind kind)
    {
        using var lines = new StringReader(text.TrimStart('\uFEFF'));
        var accepted = new List<CharacterSettingValue>();
        var visited = 0;
        while (lines.ReadLine() is { } line)
        {
            if (++visited > SettingDriftReport.MaximumLines) throw new InvalidDataException("The character cache has too many lines.");
            if (ParseLine(line.AsSpan().Trim(), kind) is { } entry) accepted.Add(entry);
        }
        // A duplicated entry is not reliable evidence, even if the file is otherwise readable.
        var entries = accepted.GroupBy(entry => entry.Name, StringComparer.Ordinal).Where(group => group.Count() == 1)
            .Select(group => group.First()).OrderBy(entry => entry.Name, StringComparer.Ordinal).ToArray();
        return (entries, visited - entries.Length);
    }

    static CharacterSettingValue? ParseLine(ReadOnlySpan<char> line, CacheKind kind)
    {
        var separator = line.IndexOfAny(' ', '\t');
        if (separator < 0 || !line[..separator].SequenceEqual(kind == CacheKind.Bindings ? "bind" : "SET")) return null;
        var fields = line[(separator + 1)..].TrimStart();
        var valueStart = fields.IndexOfAny(' ', '\t');
        if (valueStart <= 0) return null;
        var name = fields[..valueStart];
        var value = fields[(valueStart + 1)..].TrimStart();
        return kind == CacheKind.Bindings
            ? CharacterSettingRules.IsBinding(name, value) ? new(name.ToString(), value.ToString()) : null
            : ParseSetting(name, value);
    }

    static CharacterSettingValue? ParseSetting(ReadOnlySpan<char> name, ReadOnlySpan<char> value) =>
        value.Length >= 2 && value[0] == '"' && value[^1] == '"' &&
        CharacterSettingRules.NormalizeSetting(name, value[1..^1]) is { } allowed ? new(name.ToString(), allowed) : null;
}
