using System.Globalization;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Market.Providers.SavedPrices;

/// <summary>Reads recent full-scan price points, not AHDB's daily or live-price caches.</summary>
internal sealed class AuctionHouseDatabaseScanProvider : ISavedPriceSource
{
    internal const string Id = "ahdb-scan";
    internal const string Revision = "1b67b60212ae057ae99543c791f3241500cfec47";
    internal const string Schema = "ahdb-forever-2.8.3";
    const long EarliestForeverScan = 1793491200; // The cutoff in the pinned History.lua.

    public SourceDescriptor Descriptor { get; } = new(
        Id, "Auction House DataBase scan (Forever)", "Player-selected AuctionDB.lua", FactTypes.Observed, Schema,
        IsFixture: false, HasAdapter: true,
        [new(SourceCapabilities.LocalScanImport, true, "Latest retained full-scan minimum and quantity-weighted median unit buyout per item.")],
        SavedPriceFile.Policy("Auction House DataBase by MooreaTV, v2.8.3"),
        "Dated asks, not sales or a live feed. Only recent numeric item history with a matching full-scan record is read. Daily rollups, suffix variants and legacy mixed-ruleset houses are not imported.");

    public bool Accepts(MarketScope scope) => scope.Ruleset.ToLowerInvariant() is "pve" or "pvp" or "rp" or "rp-pvp" or "hardcore";

    public IReadOnlyList<SavedPriceBoard>? Read(string content, DateTimeOffset now)
    {
        var file = LuaDataParser.Parse(content, LuaParseLimits.Default);
        if (!SavedPriceFile.TryReadBoards(file, "AuctionDBForeverSaved", "houses", out var root, out var houses))
        {
            return null;
        }

        var legacyRealm = root.TryGetField("legacyRealm", out var legacy) && legacy is LuaString text ? text.Value : null;
        if (PinnedLayouts.Refusal(file.Values!, "auction-house-database") is not null) return null;

        var boards = new List<SavedPriceBoard>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in houses.Entries)
        {
            if (entry.Key is not LuaString key || !SavedPriceFile.IsBoardKey(key.Value) || !keys.Add(key.Value))
            {
                return null;
            }

            if (IsForeverHouse(key.Value, legacyRealm) && entry.Value is LuaTable house
                && ReadHouse(key.Value, house, now) is { } board)
            {
                boards.Add(board);
            }
        }

        return boards;
    }

    static bool IsForeverHouse(string key, string? legacyRealm)
    {
        var space = key.LastIndexOf(' ');
        if (space <= 0 || key[(space + 1)..] is not ("Alliance" or "Horde" or "Neutral"))
        {
            return false;
        }

        var realm = key[..space];
        return realm != legacyRealm && realm.Contains("-forever-", StringComparison.Ordinal);
    }

    static HashSet<long>? ScanTimes(LuaTable house)
    {
        if (!house.TryGetField("scans", out var scanField) || scanField is not LuaTable { Entries.Count: <= 100 } scans
            || !SavedPriceFile.IsArray(scans))
        {
            return null;
        }

        return scans.Entries.Select(entry => entry.Value).OfType<LuaTable>()
            .Where(scan => scan.Entries.Count == 3 && SavedPriceFile.IsArray(scan)
                && SavedPriceFile.NumberAt(scan, 2) is >= 0 && SavedPriceFile.NumberAt(scan, 3) is >= 0)
            .Select(scan => SavedPriceFile.NumberAt(scan, 1)).OfType<long>().ToHashSet();
    }

    static SavedPriceBoard? ReadHouse(string key, LuaTable house, DateTimeOffset now)
    {
        if (ScanTimes(house) is not { } scanTimes || !house.TryGetField("items", out var itemField) || itemField is not LuaTable items)
        {
            return null;
        }

        var prices = new List<ItemSnapshots>();
        var ids = new HashSet<int>();
        var skipped = 0;
        foreach (var entry in items.Entries)
        {
            if (entry.Key is not LuaNumber { Integer: > 0 and <= int.MaxValue } number)
            {
                skipped++;
                continue;
            }

            var id = (int)number.Integer!.Value;
            if (!ids.Add(id))
            {
                return null;
            }

            if (entry.Value is LuaString history && RecentPoint(id, history.Value, scanTimes, now) is { } item)
            {
                prices.Add(item);
            }
            else
            {
                skipped++;
            }
        }

        return new(key, prices, skipped);
    }

    static ItemSnapshots? RecentPoint(int id, string history, HashSet<long> scanTimes, DateTimeOffset now)
    {
        var text = history.AsSpan();
        var point = text[(text.LastIndexOf(' ') + 1)..];
        Span<Range> fields = stackalloc Range[5];
        if (point.Split(fields, ',') != 4 || !ReadInteger(point[fields[0]], out var time)
            || time < EarliestForeverScan || !scanTimes.Contains(time) || !SavedPriceFile.TryDate(time, now, out var observedAt))
        {
            return null;
        }

        return ReadInteger(point[fields[1]], out var min) && min > 0
            && ReadInteger(point[fields[2]], out var median) && median >= min && median <= SavedPriceFile.MaximumCopper
            && ReadInteger(point[fields[3]], out var quantity) && quantity > 0
                ? SavedPriceFile.Item(id, observedAt, min, median)
                : null;
    }

    static bool ReadInteger(ReadOnlySpan<char> value, out long number) =>
        long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
