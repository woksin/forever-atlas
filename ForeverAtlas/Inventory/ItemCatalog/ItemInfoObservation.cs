using System.Text;

namespace ForeverAtlas.Inventory.ItemCatalog;

public record ItemInfoObservation(
    int ItemId,
    DateTimeOffset ObservedAt,
    string Name,
    int? Quality = null,
    int? ItemLevel = null,
    int? RequiredLevel = null,
    int? ClassId = null,
    int? SubclassId = null,
    string? EquipSlot = null,
    int? StackSize = null,
    long? VendorSellCopper = null,
    string? Icon = null,
    ObservedItemStat[]? Stats = null,
    int? Armor = null)
{
    internal const int MaximumRows = 512;

    internal bool IsValid() =>
        ItemId > 0 && ObservedAt > DateTimeOffset.UnixEpoch && IsPlain(Name, 128) &&
        Quality is null or >= 0 && ItemLevel is null or >= 0 && RequiredLevel is null or >= 0 &&
        ClassId is null or >= 0 && SubclassId is null or >= 0 && StackSize is null or > 0 &&
        VendorSellCopper is null or (>= 0 and <= 9007199254740991) &&
        (EquipSlot is null || IsPlain(EquipSlot, 64)) && (Icon is null || IsPlain(Icon, 256)) &&
        (Armor is null or (>= 0 and <= ObservedItemStat.MaximumValue)) && ValidStats(Stats);

    static bool ValidStats(ObservedItemStat[]? stats) => stats is null ||
        (stats.Length is > 0 and <= ObservedItemStat.MaximumCount &&
            stats.All(stat => stat is not null && ObservedItemStat.IsToken(stat.Token) && stat.Value is >= -ObservedItemStat.MaximumValue and <= ObservedItemStat.MaximumValue) &&
            stats.Select(stat => stat.Token).Distinct(StringComparer.Ordinal).Count() == stats.Length);

    static bool IsPlain(string? value, int max) => value is { Length: > 0 } && Encoding.UTF8.GetByteCount(value) <= max &&
        !string.IsNullOrWhiteSpace(value) && !value.Contains('|') && !value.Any(char.IsControl);
}

public record ObservedItemStat(string Token, decimal Value)
{
    internal const int MaximumCount = 32;
    internal const int MaximumValue = 1_000_000;

    internal static bool IsToken(string? token) => token is { Length: > 0 and <= 64 } &&
        token.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');
}
