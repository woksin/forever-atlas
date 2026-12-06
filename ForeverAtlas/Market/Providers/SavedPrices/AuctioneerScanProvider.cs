using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Market.Providers.SavedPrices;

/// <summary>Reads only the on-disk scan image of the pinned Auctioneer Classic Era compatibility release.</summary>
internal sealed class AuctioneerScanProvider : ISavedPriceSource
{
    internal const string Id = "auctioneer-classic-era-scan";
    internal const string Revision = "f983d829940a07055ea4e615eb381de471ab954d";
    internal const string Schema = "auctioneer-classic-era-1.15.9.2-scandata-1.4";
    const int MaxRopeBytes = 2 * 1024 * 1024;

    internal static readonly LuaParseLimits OuterLimits = LuaParseLimits.Default with { MaxStringBytes = MaxRopeBytes };
    internal static readonly LuaParseLimits RopeLimits = new(MaxInputBytes: MaxRopeBytes, MaxDepth: 2, MaxEntries: 200_000);

    public SourceDescriptor Descriptor { get; } = new(
        Id, "Auctioneer scan (Classic Era)", "Player-selected Auc-ScanData.lua", FactTypes.Observed, Schema,
        IsFixture: false, HasAdapter: true,
        [new(SourceCapabilities.LocalScanImport, true, "Minimum unit buyout among each item's most recently observed scan rows.")],
        SavedPriceFile.Policy("Norganna's Auctioneer Suite; Classic Era compatibility fork v1.15.9.2"),
        "Classic Era only. Scan images can contain partial scans, so the dated asks are not a complete order book. The Forever port and addon appraisal or sale statistics are not supported.");

    public bool Accepts(MarketScope scope) => SavedPriceFile.IsClassicEra(scope);

    public IReadOnlyList<SavedPriceBoard>? Read(string content, DateTimeOffset now)
    {
        var file = LuaDataParser.ParsePackedAssignments(content, OuterLimits);
        if (!SavedPriceFile.TryReadBoards(file, "AucScanData", "scans", out var root, out var scans)
            || !root.TryGetField("Version", out var version) || version is not LuaNumber { Fractional: 1.4 })
        {
            return null;
        }

        if (PinnedLayouts.Refusal(file.Values!, "auctioneer") is not null) return null;

        var boards = new List<SavedPriceBoard>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in scans.Entries)
        {
            if (entry.Key is not LuaString key || !SavedPriceFile.IsBoardKey(key.Value) || !keys.Add(key.Value))
            {
                return null;
            }

            if (IsRealmFactionKey(key.Value) && entry.Value is LuaTable scan && ReadImage(key.Value, scan, now) is { } board)
            {
                boards.Add(board);
            }
        }

        return boards;
    }

    static bool IsRealmFactionKey(string key)
    {
        var separator = key.LastIndexOf('_');
        return separator > 0 && key[(separator + 1)..] is "Alliance" or "Horde" or "Neutral";
    }

    static SavedPriceBoard? ReadImage(string key, LuaTable scan, DateTimeOffset now)
    {
        if (PackedRopes(scan) is not { } ropes)
        {
            return null;
        }

        var prices = new Dictionary<int, ScanListing>();
        var skipped = 0;
        foreach (var entry in ropes.Entries)
        {
            if (entry.Value is not LuaString rope || !ReadRope(rope, now, prices, ref skipped))
            {
                return null; // a corrupt rope makes the entire image unreliable
            }
        }

        return new(key, prices.Values.Where(listing => listing.UnitBuyout > 0)
            .Select(listing => new ItemSnapshots(listing.ItemId, string.Empty, string.Empty,
                [new(listing.ObservedAt, listing.UnitBuyout, null, null, null, null) { MinimumAskStackQuantity = listing.Quantity }]))
            .ToArray(), skipped);
    }

    static LuaTable? PackedRopes(LuaTable scan)
    {
        if (!scan.TryGetField("image", out var image) || image is not LuaString { Value: "rope" })
        {
            return null;
        }

        return scan.TryGetField("ropes", out var field) && field is LuaTable { Entries.Count: <= 64 } ropes
            && SavedPriceFile.IsArray(ropes) ? ropes : null;
    }

    static bool ReadRope(LuaString rope, DateTimeOffset now, Dictionary<int, ScanListing> prices, ref int skipped)
    {
        if (LuaDataParser.ParseReturnedTable(rope.Value, RopeLimits) is not { } rows || !SavedPriceFile.IsArray(rows))
        {
            return false;
        }

        foreach (var row in rows.Entries)
        {
            if (row.Value is not LuaTable listing || ReadListing(listing, now) is not { } observation)
            {
                skipped++;
                continue;
            }

            KeepLatest(observation, prices);
            if (observation.UnitBuyout == 0)
            {
                skipped++;
            }
        }

        return true;
    }

    static ScanListing? ReadListing(LuaTable listing, DateTimeOffset now)
    {
        // Pinned CoreConst slots: scan time, stack count, total buyout, permanent flags, item ID.
        if (listing.Entries.Count is < 23 or > 27 || !SavedPriceFile.IsArray(listing))
        {
            return null;
        }

        var time = SavedPriceFile.NumberAt(listing, 8);
        var count = SavedPriceFile.NumberAt(listing, 11);
        var buyout = SavedPriceFile.NumberAt(listing, 17);
        var itemId = SavedPriceFile.NumberAt(listing, 23);
        if (time is not long seconds || !SavedPriceFile.TryDate(seconds, now, out var at)
            || SavedPriceFile.NumberAt(listing, 21) != 0 || itemId is null or <= 0 or > int.MaxValue)
        {
            return null;
        }

        return count is long units && UnitBuyout(buyout, units) is long copper ? new((int)itemId.Value, at, copper, units) : null;
    }

    static long? UnitBuyout(long? buyout, long? count)
    {
        if (buyout is null or < 0 || count is null or <= 0)
        {
            return null;
        }

        var copper = buyout.Value / count.Value;
        return copper <= SavedPriceFile.MaximumCopper ? copper : null;
    }

    static void KeepLatest(ScanListing listing, Dictionary<int, ScanListing> prices)
    {
        if (!prices.TryGetValue(listing.ItemId, out var current) || current.ObservedAt < listing.ObservedAt ||
            current.ObservedAt == listing.ObservedAt && listing.UnitBuyout > 0 && (current.UnitBuyout == 0 ||
                listing.UnitBuyout < current.UnitBuyout || listing.UnitBuyout == current.UnitBuyout && listing.Quantity > current.Quantity))
        {
            prices[listing.ItemId] = listing;
        }
    }

    readonly record struct ScanListing(int ItemId, DateTimeOffset ObservedAt, long UnitBuyout, long Quantity);
}
