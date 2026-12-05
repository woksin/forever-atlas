using System.Globalization;
using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal enum FigureKind
{
    LedgerPace,
    FarmRate,
    SharedMarket,
    StorageSpace,
    StorageVendor,
    StorageVendorTotal,
    StorageConsolidation,
    LevelingEta,
    ScorecardAdvice,
    ScorecardLoot
}

internal sealed record FigureId(string Value, FigureKind Kind)
{
    const int MaximumLength = 128;

    internal Guid EntityId { get; init; }
    internal int ItemId { get; init; }
    internal string? Location { get; init; }
    internal DateOnly Week { get; init; }
    internal TimeZoneInfo? TimeZone { get; init; }

    internal static FigureId? Parse(string? value) => value is null or { Length: 0 or > MaximumLength } ? null : Parse(value, value.Split(':'));

    static FigureId? Parse(string value, string[] parts) => parts switch
    {
        ["gold-goal-feasibility", var id, var component] => GoldGoal(value, id, component),
        ["leveling-eta", var id] when Entity(id, out var character) => new(value, FigureKind.LevelingEta) { EntityId = character },
        ["storage-advice", .. var storage] => Storage(value, storage),
        ["scorecard", "advice" or "loot", var week, var zone] => Scorecard(new(value, parts[1] == "advice" ? FigureKind.ScorecardAdvice : FigureKind.ScorecardLoot), week, zone),
        ["sell-through-adjusted-value" or "market-price-quote", var item] when Item(item, out _) => new(value, FigureKind.SharedMarket),
        _ => null
    };

    static FigureId? GoldGoal(string value, string entity, string component)
    {
        if (!Entity(entity, out var goal)) return null;
        return component switch
        {
            "ledger-pace" => new(value, FigureKind.LedgerPace) { EntityId = goal },
            "farm-rate" => new(value, FigureKind.FarmRate) { EntityId = goal },
            "liquid-stock" => new(value, FigureKind.SharedMarket),
            _ => null
        };
    }

    static FigureId? Storage(string value, string[] parts) => parts switch
    {
        ["consolidation", var item] when Item(item, out var id) => new(value, FigureKind.StorageConsolidation) { ItemId = id },
        [var id, InventoryLocation.Bags or InventoryLocation.Bank or "general-bags"] when Entity(id, out var character) =>
            new(value, FigureKind.StorageSpace) { EntityId = character, Location = parts[1] },
        [var id, "vendor-total"] when Entity(id, out var character) => new(value, FigureKind.StorageVendorTotal) { EntityId = character },
        [var id, "vendor", var item] when Entity(id, out var character) && Item(item, out var itemId) =>
            new(value, FigureKind.StorageVendor) { EntityId = character, ItemId = itemId },
        _ => null
    };

    static FigureId? Scorecard(FigureId figure, string week, string zone)
    {
        if (!Monday(week, out var monday) || !ValidZone(zone) || !TimeZoneInfo.TryFindSystemTimeZoneById(zone, out var timeZone)) return null;
        return figure with { Week = monday, TimeZone = timeZone };
    }

    static bool Monday(string date, out DateOnly monday) =>
        DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out monday) &&
        monday.DayOfWeek == DayOfWeek.Monday && date == monday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    static bool ValidZone(string zone) => zone.Length is > 0 and <= 64 && zone.All(ZoneCharacter);

    static bool ZoneCharacter(char value) => char.IsAsciiLetterOrDigit(value) || value is '/' or '_' or '-' or '+';

    static bool Entity(string value, out Guid id)
    {
        id = default;
        return value.Length == 36 && Guid.TryParseExact(value, "D", out id) && id != Guid.Empty && value == id.ToString("D");
    }

    static bool Item(string value, out int item) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out item) && item > 0 &&
        value == item.ToString(CultureInfo.InvariantCulture);
}
