using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Agenda.SoftReserves;

public record SoftReserveKey(CharacterId OwnerId, DateTimeOffset WeekOf, string Raid, int? ItemId, string? ItemName)
{
    internal bool IsValid() => OwnerId is not null && OwnerId != CharacterId.NotSet && IsDate(WeekOf) &&
        Plain(Raid, 96) && (ItemId is > 0 ? ItemName is null : ItemId is null && Plain(ItemName, 128));

    internal SoftReserveKey Normalized() => this with { Raid = Raid.Trim(), ItemName = ItemName?.Trim() };

    internal SoftReserveKey Identity() => this with { Raid = Raid.Trim().ToUpperInvariant(), ItemName = ItemName?.Trim().ToUpperInvariant() };

    internal static bool IsDate(DateTimeOffset value) => value > DateTimeOffset.UnixEpoch &&
        value < DateTimeOffset.MaxValue.AddDays(-7) && value.Offset == TimeSpan.Zero && value.TimeOfDay == TimeSpan.Zero;

    internal static bool Plain(string? value, int length) => value is not null && value.Length <= length &&
        !string.IsNullOrWhiteSpace(value) && !value.Any(char.IsControl);
}

public record SoftReserveDetails(SoftReserveKey Key, DateTimeOffset RaidOn, string? Note, string? LootTool)
{
    internal bool IsValid() => Key is not null && Key.IsValid() && SoftReserveKey.IsDate(RaidOn) &&
        RaidOn >= Key.WeekOf && RaidOn < Key.WeekOf.AddDays(7) &&
        (Note is null || SoftReserveKey.Plain(Note, 160)) && (LootTool is null || SoftReserveKey.Plain(LootTool, 64));

    internal SoftReserveDetails Normalized() => this with { Key = Key.Normalized(), Note = Note?.Trim(), LootTool = LootTool?.Trim() };
}
