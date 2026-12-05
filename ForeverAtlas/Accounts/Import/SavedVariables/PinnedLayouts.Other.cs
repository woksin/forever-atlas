namespace ForeverAtlas.Accounts.Import.SavedVariables;

static partial class PinnedLayouts
{
    static Layout[] OtherLayouts() =>
    [
        Several("allthethings", "AllTheThings", ["ATTAccountWideData", "ATTCharacterData"], (name, root) =>
        {
            if (name == "ATTAccountWideData") CheckAttCategories(root);
            else root.Rows(character => character.Table(CheckAttCategories), "string");
        }),
        new("autobiographer", "AutoBiographer", ["AUTOBIOGRAPHER_EVENTS_CHAR", "AUTOBIOGRAPHER_INFO_CHAR"], CheckAutoBiographer),
        Single("itemrack", "ItemRack", "ItemRackUser", root => root.Field("Sets").Rows(set => set.Table(row =>
            row.Field("equip").Rows(slot => slot.StringOrZero(), "integer")), "string",
            useKey: key => key is not LuaString { Value: ['~', ..] })),
        Single("outfitter", "Outfitter", "gOutfitter_Settings", CheckOutfitter),
        Several("gathermate2", "GatherMate2", ["GatherMate2HerbDB", "GatherMate2MineDB", "GatherMate2FishDB", "GatherMate2GasDB",
            "GatherMate2TreasureDB", "GatherMate2ArchaeologyDB", "GatherMate2LoggingDB"], (_, root) =>
            root.Rows(zone => zone.Rows(node => node.Integer(), "integer"), "integer")),
        Single("lootappraiser-reloaded", "LootAppraiser Reloaded", "LALootDB", CheckLootAppraiser),
        Single("auction-house-database", "Auction House DataBase", "AuctionDBForeverSaved", CheckAuctionHouseDatabase),
        Single("auctioneer", "Auctioneer (Classic Era)", "AucScanData", CheckAuctioneer)
    ];

    static void CheckAttCategories(LayoutShape scope)
    {
        foreach (var field in new[] { "BattlePets", "Factions", "FlightPaths", "Mounts", "Quests", "Spells", "Toys" })
            scope.Field(field).Rows(marker => marker.CollectionMarker(), "integer", optional: true);
        scope.Field("TimeStamps").Table(optional: true);
    }

    static void CheckAutoBiographer(IReadOnlyDictionary<string, LuaValue> values, List<LayoutDifference> differences)
    {
        LayoutShape.Root("AUTOBIOGRAPHER_EVENTS_CHAR", values, differences).Rows(entry => entry.Table(CheckJourney), "integer");
        LayoutShape.Root("AUTOBIOGRAPHER_INFO_CHAR", values, differences).Table(info =>
        {
            info.Field("DatabaseVersion").Version(value => value is LuaNumber { Integer: 25 }, optional: true);
            info.Field("PlayerGuid").Text(optional: true);
        }, optional: true);
    }

    static void CheckJourney(LayoutShape row)
    {
        Fields(row, integers: ["Type", "SubType"]);
        var type = row.Field("SubType");
        if (!new long[] { 0, 6, 7, 8, 11, 12 }.Any(kind => type.Is(new LuaNumber(kind)))) return;
        row.Field("Timestamp").Integer();
        if (type.Is(new LuaNumber(0))) Fields(row, ["BossName"], ["BossId"]);
        if (type.Is(new LuaNumber(6))) Fields(row, integers: ["LevelNum"]);
        if (type.Is(new LuaNumber(7)))
        {
            row.Field("KillerLevel").Integer(optional: true);
            row.Field("KillerCuid").Integer(optional: true);
            row.Field("EnvironmentalType").Text(optional: true);
        }
        if (type.Is(new LuaNumber(8))) Fields(row, ["QuestTitle"], ["QuestId"]);
        if (type.Is(new LuaNumber(11))) Fields(row, ["SubZoneName"]);
        if (type.Is(new LuaNumber(12))) Fields(row, ["ZoneName"]);
    }

    static void CheckOutfitter(LayoutShape root)
    {
        IntegerVersion(22)(root.Field("Version"));
        root.Field("Outfits").Rows(category => category.Rows(outfit => outfit.Table(row =>
        {
            row.Field("Name").Text();
            row.Field("StoredInEM").Boolean(optional: true);
            if (!row.Field("StoredInEM").Is(new LuaBoolean(true)))
                row.Field("Items").Rows(slot => slot.Table(item => item.Field("Code").Integer()), "string");
        })));
    }

    static void CheckLootAppraiser(LayoutShape root) => root.Field("global").Table(global =>
    {
        global.Field("dbVersion").Version(value => value is LuaNumber { Integer: 2 }, optional: true);
        global.Field("sessions").Rows(session => session.Table(row =>
        {
            Fields(row, ["player"], ["id", "startTime", "endTime", "duration"]);
            row.Field("totalValue").Integer(optional: true);
        }), "integer", optional: true);
    }, optional: true);

    static void CheckAuctionHouseDatabase(LayoutShape root)
    {
        root.Field("legacyRealm").Text(optional: true);
        root.Field("houses").Rows(house => house.Table(row =>
        {
            row.Field("scans").Rows(scan => scan.Rows(number => number.Integer(), "integer"), "integer");
            row.Field("items").Rows(item => item.EncodedRow(IsAuctionHistory), "integer");
        }), "string", useKey: key => key is LuaString { Value: var name } && name.Contains("-forever-", StringComparison.Ordinal));
    }

    static bool IsAuctionHistory(string history)
    {
        var point = history.AsSpan()[(history.LastIndexOf(' ') + 1)..];
        Span<Range> fields = stackalloc Range[5];
        if (point.Split(fields, ',') != 4) return false;
        for (var index = 0; index < 4; index++)
        {
            if (!long.TryParse(point[fields[index]], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _))
                return false;
        }
        return true;
    }

    static void CheckAuctioneer(LayoutShape root)
    {
        root.Field("Version").Version(value => value is LuaNumber { Fractional: 1.4 });
        root.Field("scans").Rows(scan => scan.Table(row =>
        {
            row.Field("image").LiteralFormat("rope");
            row.Field("ropes").Rows(rope => rope.PackedAuctioneer(), "integer");
        }), "string", useKey: key => key is LuaString { Value: var name } && name.LastIndexOf('_') is > 0 and var split &&
            name[(split + 1)..] is "Alliance" or "Horde" or "Neutral");
    }
}
