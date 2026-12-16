namespace ForeverAtlas.Settings.SettingDrift;

public sealed record CharacterSettingValue(string Name, string Value);

public sealed record CharacterSettingCache(DateTimeOffset ModifiedAt, int SkippedLines, CharacterSettingValue[] Entries)
{
    internal bool IsValid(bool bindings) => ModifiedAt >= DateTimeOffset.UnixEpoch && HasValidLineCount() &&
        Entries.All(entry => ValidEntry(entry, bindings)) && Entries.DistinctBy(entry => entry.Name).Count() == Entries.Length;

    bool HasValidLineCount() => SkippedLines >= 0 && Entries is not null && Entries.Length <= SettingDriftReport.MaximumLines - SkippedLines;

    internal bool SameAs(CharacterSettingCache other) => ModifiedAt == other.ModifiedAt && SkippedLines == other.SkippedLines &&
        Entries.SequenceEqual(other.Entries);

    static bool ValidEntry(CharacterSettingValue? entry, bool bindings) => entry is { Name: not null, Value: not null } &&
        (bindings ? CharacterSettingRules.IsBinding(entry.Name, entry.Value) : CharacterSettingRules.NormalizeSetting(entry.Name, entry.Value) == entry.Value);
}

public sealed record CharacterSettingReading(Guid CharacterId, CharacterSettingCache? Bindings, CharacterSettingCache? Settings)
{
    internal bool IsValid() => CharacterId != Guid.Empty && (Bindings?.IsValid(bindings: true) ?? true) && (Settings?.IsValid(bindings: false) ?? true);

    internal bool SameAs(CharacterSettingReading other) => CharacterId == other.CharacterId &&
        CachesMatch(Bindings, other.Bindings) && CachesMatch(Settings, other.Settings);

    static bool CachesMatch(CharacterSettingCache? left, CharacterSettingCache? right) =>
        left is null ? right is null : right is not null && left.SameAs(right);
}

/// <summary>Bounded observations with Atlas character IDs, not account or filesystem identifiers.</summary>
public sealed record SettingDriftReport(CharacterSettingReading[] Characters)
{
    public const int MaximumCharacters = 16;
    public const int MaximumLines = 1024;

    internal bool IsValid() => Characters is { Length: > 0 and <= MaximumCharacters } &&
        Characters.All(reading => reading is not null && reading.IsValid()) &&
        Characters.DistinctBy(reading => reading.CharacterId).Count() == Characters.Length;

    internal bool SameAs(SettingDriftReport? other) => other is not null && Characters.Length == other.Characters.Length &&
        Characters.Zip(other.Characters).All(pair => pair.First.SameAs(pair.Second));
}
