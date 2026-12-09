using System.Text;

namespace ForeverAtlas.Farming.LootLog;

public record LootLogExport(int Version, LootWindowObservation[] Windows)
{
    internal const int CurrentVersion = 1;
    internal const int MaximumRows = 2000;

    internal bool IsValid() => Version == CurrentVersion && Windows is { Length: <= MaximumRows } &&
        Windows.All(window => window is not null && window.IsValid()) &&
        Windows.Sum(window => window.RowCount()) <= MaximumRows &&
        Windows.Select(window => window.RecordId).Distinct(StringComparer.Ordinal).Count() == Windows.Length;
}

public record LootWindowObservation(string RecordId, DateTimeOffset ObservedAt, int? MapId, bool IsRateSample, LootSourceObservation[] Sources)
{
    internal const int MaximumRows = 128;

    internal int RowCount() => 1 + Sources.Sum(source => 1 + source.Items.Length);

    internal bool IsValid() => IsPlain(RecordId) && ObservedAt > DateTimeOffset.UnixEpoch && MapId is null or > 0 && ValidSources();

    bool ValidSources() => Sources is { Length: > 0 and < MaximumRows } &&
        Sources.All(source => source is not null && source.IsValid() && (!IsRateSample || source.SourceType is not null)) &&
        RowCount() <= MaximumRows && Sources.Select(source => (source.SourceType, source.SourceId)).Distinct().Count() == Sources.Length;

    internal static bool IsPlain(string? value) => !string.IsNullOrWhiteSpace(value) && Encoding.UTF8.GetByteCount(value) <= 128 &&
        !value.Contains('|') && !value.Any(char.IsControl);
}

public record LootSourceObservation(string? SourceType, int? SourceId, string? SourceName, LootItemObservation[] Items)
{
    internal bool IsValid() => (SourceType switch
        {
            "Creature" or "GameObject" => SourceId is > 0,
            "Item" => SourceId is null,
            null => SourceId is null && SourceName is null && Items is { Length: > 0 },
            _ => false
        }) && (SourceName is null || LootWindowObservation.IsPlain(SourceName)) &&
        Items is { Length: < LootWindowObservation.MaximumRows } && Items.All(item => item is { ItemId: > 0, Quantity: > 0 });
}

public record LootItemObservation(int ItemId, int Quantity);
