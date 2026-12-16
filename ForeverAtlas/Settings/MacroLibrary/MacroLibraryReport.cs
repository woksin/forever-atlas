namespace ForeverAtlas.Settings.MacroLibrary;

/// <summary>An opaque account ID chosen in the Connector, or an Atlas character ID.</summary>
public sealed record MacroSourceKey(Guid Id, bool IsAccount);

public enum MacroCacheStatus { Unreadable, Readable }

public sealed record MacroEntry(int Id, string Name, string Icon, string Body)
{
    internal bool IsValid() => Id > 0 && HasValidName() && HasValidIcon() && HasValidBody();

    bool HasValidName() => Name is { Length: > 0 and <= 64 } && !string.IsNullOrWhiteSpace(Name) && !Name.Any(char.IsControl);
    bool HasValidIcon() => Icon is { Length: > 0 and <= 128 } && !Icon.Any(character => char.IsWhiteSpace(character) || char.IsControl(character));
    bool HasValidBody() => Body is { Length: <= 1024 } && !Body.Any(character => character != '\n' && char.IsControl(character));

    internal int Length => Name.Length + Icon.Length + Body.Length;
    internal int Lines => 2 + (Body.Length == 0 ? 0 : 1 + Body.AsSpan().Count('\n'));
}

/// <summary>Content metadata is unavailable when the file cannot safely be read; a parse failure still has metadata.</summary>
public sealed record MacroLibraryVersion(DateTimeOffset? ModifiedAt, string? ContentHash, MacroCacheStatus Status, MacroEntry[] Macros)
{
    public const int MaximumMacros = 128;
    public const int MaximumLines = 1024;
    public const int MaximumTextLength = 8192;

    internal bool IsValid() => HasValidMetadata() && (Status switch
    {
        MacroCacheStatus.Unreadable => Macros is { Length: 0 },
        MacroCacheStatus.Readable => ContentHash is not null && HasValidEntries(),
        _ => false,
    });

    bool HasValidMetadata() => ContentHash is null ? ModifiedAt is null :
        ModifiedAt >= DateTimeOffset.UnixEpoch && ContentHash is { Length: 64 } &&
        ContentHash.All(character => character is (>= '0' and <= '9') or (>= 'a' and <= 'f'));

    bool HasValidEntries() => Macros is { Length: <= MaximumMacros } && Macros.All(entry => entry is not null && entry.IsValid()) &&
        Macros.DistinctBy(entry => entry.Id).Count() == Macros.Length && Macros.Sum(entry => entry.Length) <= MaximumTextLength &&
        Macros.Sum(entry => entry.Lines) <= MaximumLines;
}

public sealed record MacroLibraryReading(MacroSourceKey Source, MacroLibraryVersion Version);

/// <summary>Bounded readings from explicitly mapped caches; never contains mapping paths or local account names as identifiers.</summary>
public sealed record MacroLibraryReport(MacroLibraryReading[] Readings)
{
    public const int MaximumSources = 16;
    public const int MaximumVersionsPerSource = 10;

    internal bool IsValid() => Readings is { Length: > 0 and <= MaximumSources } &&
        Readings.All(reading => reading is { Source.Id: var id, Version: not null } && id != Guid.Empty && reading.Version.IsValid()) &&
        Readings.DistinctBy(reading => reading.Source).Count() == Readings.Length;
}
