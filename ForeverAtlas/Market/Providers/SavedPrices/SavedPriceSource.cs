using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Market.Providers.SavedPrices;

internal interface ISavedPriceSource : IMarketProvider
{
    IReadOnlyList<SavedPriceBoard>? Read(string content, DateTimeOffset now);

    bool Accepts(MarketScope scope);
}

internal record SavedPriceBoard(string Key, IReadOnlyList<ItemSnapshots> Items, int SkippedRows);

internal static class SavedPriceFile
{
    internal static bool TryReadBoards(LuaParseResult file, string rootName, string boardsField, out LuaTable root, out LuaTable boards)
    {
        if (file.Values is { } assignments && assignments.TryGetValue(rootName, out var value) && value is LuaTable table
            && table.TryGetField(boardsField, out var field) && field is LuaTable { Entries.Count: <= 64 } boardTable)
        {
            root = table;
            boards = boardTable;
            return true;
        }

        root = boards = null!;
        return false;
    }

    internal static bool IsBoardKey(string key) =>
        key.Length is > 0 and <= 128 && !string.IsNullOrWhiteSpace(key) && !key.Any(char.IsControl);

    // Called only for tables whose positional keys have already been checked by IsArray.
    internal static long? NumberAt(LuaTable table, int index) =>
        index <= table.Entries.Count && table.Entries[index - 1].Value is LuaNumber value ? value.Integer : null;

    internal static bool IsArray(LuaTable table) => table.Entries.Select((entry, index) =>
        entry.Key is LuaNumber number && number.Integer == index + 1).All(inOrder => inOrder);

    internal static bool TryDate(long seconds, DateTimeOffset now, out DateTimeOffset observedAt)
    {
        if (seconds > 0 && seconds <= now.AddMinutes(10).ToUnixTimeSeconds())
        {
            observedAt = DateTimeOffset.FromUnixTimeSeconds(seconds);
            return true;
        }

        observedAt = default;
        return false;
    }

    internal static bool IsClassicEra(MarketScope scope) =>
        scope.Ruleset.Trim().Replace(' ', '-').StartsWith("classic-era-", StringComparison.OrdinalIgnoreCase);

    internal const long MaximumCopper = 100_000_000_000;

    internal static ItemSnapshots Item(int itemId, DateTimeOffset observedAt, long minimum, long? median = null) =>
        new(itemId, string.Empty, string.Empty, [new(observedAt, minimum, median, null, null, null)]);

    internal static SourcePolicy Policy(string attribution) => new(
        Enabled: true,
        TermsStatuses.Reviewed,
        new DateOnly(2026, 12, 5),
        "Read-only import of the player-selected local SavedVariables file. No service credentials.",
        "Manual import only; no external calls.",
        "After an in-game scan is saved and the player imports the file again.",
        "Normalized observations are retained locally. The file itself is not stored.",
        attribution,
        "Choose the supported file in Settings and confirm the market scope. See ADR 0114 for terms and supported versions.");
}
