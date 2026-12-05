using System.Security.Cryptography;
using System.Text.Json;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Farming.GatherMate.Importing;

static class GatherMateFile
{
    // Keep one atomic snapshot event comfortably smaller than the bounded raw file.
    const int MaxNodes = 25_000;

    // GatherMate2 1.52.7, GatherMate2.lua (RegisterDBType). No storage from separate addons.
    static readonly (string Field, string Category)[] Databases =
    [
        ("GatherMate2HerbDB", "Herb Gathering"),
        ("GatherMate2MineDB", "Mining"),
        ("GatherMate2FishDB", "Fishing"),
        ("GatherMate2GasDB", "Extract Gas"),
        ("GatherMate2TreasureDB", "Treasure"),
        ("GatherMate2ArchaeologyDB", "Archaeology"),
        ("GatherMate2LoggingDB", "Logging")
    ];

    internal static Result<GatherMateNodeSnapshot, ValidationResult> Parse(string content)
    {
        var parsed = LuaDataParser.Parse(content, LuaParseLimits.Default);
        if (parsed.Values is not { } values)
        {
            return Invalid("The file is not supported SavedVariables data or exceeds the parser limits.");
        }

        if (PinnedLayouts.Refusal(values, "gathermate2") is { } drift) return drift;

        var nodes = new List<GatherMateNode>();
        foreach (var (field, category) in Databases)
        {
            if (values.TryGetValue(field, out var value) && ReadDatabase(value, category, nodes) is { } error)
            {
                return error;
            }
        }

        if (nodes.Count == 0)
        {
            return Invalid("No nodes were found in the base GatherMate2 databases.");
        }

        var ordered = nodes.OrderBy(node => node.Category, StringComparer.Ordinal)
            .ThenBy(node => node.MapId).ThenBy(node => node.PackedCoordinate).ToArray();
        var fingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(ordered)));
        return new GatherMateNodeSnapshot(fingerprint, ordered);
    }

    static ValidationResult? ReadDatabase(LuaValue value, string category, List<GatherMateNode> nodes)
    {
        if (value is not LuaTable database)
        {
            return Invalid("A GatherMate2 node database is not a table.");
        }

        var seenMaps = new HashSet<int>();
        foreach (var (key, zone) in database.Entries)
        {
            if (key is not LuaNumber { Integer: > 0 and <= int.MaxValue and var mapId } || zone is not LuaTable entries)
            {
                return Invalid("A GatherMate2 map entry must have a positive map ID and a node table.");
            }

            if (!seenMaps.Add((int)mapId))
            {
                return Invalid("A GatherMate2 map entry repeats a map ID in its category.");
            }

            if (ReadZone((int)mapId, category, entries, nodes) is { } error)
            {
                return error;
            }
        }

        return null;
    }

    static ValidationResult? ReadZone(int mapId, string category, LuaTable zone, List<GatherMateNode> nodes)
    {
        var seenCoordinates = new HashSet<long>();
        foreach (var (key, value) in zone.Entries)
        {
            if (key is not LuaNumber { Integer: >= 0 and <= 9_999_999_900L and var coordinate } || coordinate % 100 != 0)
            {
                return Invalid("A GatherMate2 node entry has an invalid packed coordinate.");
            }

            if (value is not LuaNumber { Integer: > 0 and <= int.MaxValue and var nodeType })
            {
                return Invalid("A GatherMate2 node entry must have a positive node type ID.");
            }

            if (!seenCoordinates.Add(coordinate))
            {
                return Invalid("A GatherMate2 node entry repeats a coordinate in its category and map.");
            }

            if (nodes.Count == MaxNodes)
            {
                return Invalid("The GatherMate2 file exceeds the limit of 25,000 nodes.");
            }

            nodes.Add(new(category, mapId, coordinate, (int)nodeType));
        }

        return null;
    }

    static ValidationResult Invalid(string message) => ValidationResult.Error(message, [nameof(ImportGatherMateNodes.Content)]);
}
