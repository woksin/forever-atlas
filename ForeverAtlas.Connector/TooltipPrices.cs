// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Text;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class TooltipPrices
{
    const int MaximumItems = 1000;
    const int MaximumFreshSeconds = 8 * 3600;
    const long MaximumUnixSecond = 253402300799;
    const long MaximumExactInteger = 9007199254740991;
    static readonly GeneratedAddonFile _file = new("Generated/TooltipPrices.lua", "ForeverAtlasTooltipPrices",
        "That addon version does not declare Generated/TooltipPrices.lua.", "The tooltip price export is invalid, expired or outside the selected scope.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<TooltipPricesDocument>(settings, settings.TooltipPricesInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(TooltipPricesDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= MaximumItems, ExpiresAt: <= MaximumUnixSecond, FreshForSeconds: >= 0 and <= MaximumFreshSeconds } &&
        document.Schema is 1 or 2 && document.FreshForSeconds % 3600 == 0 &&
        HasCurrentTimestamps(document.GeneratedAt, document.ExpiresAt, now) &&
        MatchesScope(document.Scope, settings.WorkspaceId, settings.TooltipPricesScope) &&
        Plain(document.Scope.AccountAlias, 120) && Plain(document.Scope.CharacterKey, 120) &&
        Plain(document.Scope.Market, 120) && Plain(document.Scope.Build, 40) &&
        document.Items.All(row => IsValidRow(row, document.Schema, document.GeneratedAt)) &&
        document.Items.DistinctBy(row => row.ItemId).Count() == document.Items.Length &&
        ValidLastTrades(document.LastTrades, document.GeneratedAt);

    static bool IsValidRow(TooltipPriceRow? row, int schema, long generatedAt) =>
        row is { ItemId: > 0, Copper: > 0 and <= MaximumExactInteger, Source: "own-scan", ObservedAt: > 0, Scans: >= 0, Days: >= 0 } &&
        row.ObservedAt <= generatedAt && (row.Scans == 0) == (row.Days == 0) && (row.WarmingUp || (row.Scans >= 3 && row.Days >= 3)) &&
        (row.BestUse is null || (schema == 2 && ValidBestUse(row.BestUse)));

    static bool ValidBestUse(TooltipBestUse use) => use switch
    {
        { Kind: "craft", GainCopper: > 0 and <= MaximumExactInteger } => Plain(use.RecipeName, 120),
        { Kind: "keep-for-goal" or "vendor" or "sell", RecipeName: null, GainCopper: null } => true,
        _ => false
    };

    static bool ValidLastTrades(LastTradeRow[]? rows, long generatedAt) => rows is null ||
        (rows.Length <= MaximumItems && rows.All(row => row is
            { ItemId: > 0, UnitCopper: > 0 and <= MaximumExactInteger, Kind: "sold" or "bought", RecordedAt: > 0 } && row.RecordedAt <= generatedAt) &&
            rows.DistinctBy(row => row.ItemId).Count() == rows.Length);

    static string Render(TooltipPricesDocument document)
    {
        var lua = AppendScope(_file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Schema), document.Scope);
        lua.Append(FormattableString.Invariant($"freshForSeconds = {document.FreshForSeconds}, items = {{\n"));
        foreach (var row in document.Items.OrderBy(row => row.ItemId))
        {
            lua.Append(FormattableString.Invariant($"    {{ itemId = {row.ItemId}, copper = {row.Copper}, observedAt = {row.ObservedAt}, source = {Literal(row.Source)}, scans = {row.Scans}, days = {row.Days}, warmingUp = {(row.WarmingUp ? "true" : "false")}"));
            if (row.BestUse is { } use) AppendBestUse(lua, use);
            lua.AppendLine(" },");
        }
        lua.Append("  }");
        if (document.LastTrades is { } lastTrades)
        {
            lua.Append(", lastTrades = {\n");
            foreach (var row in lastTrades.OrderBy(row => row.ItemId))
                lua.AppendLine(FormattableString.Invariant($"    {{ itemId = {row.ItemId}, unitCopper = {row.UnitCopper}, kind = {Literal(row.Kind)}, recordedAt = {row.RecordedAt} }},"));
            lua.Append("  }");
        }
        lua.Append("\n}\n");
        // Workspace erasure must be able to read the generated file. Lua literals are ASCII after escaping.
        if (document.Schema == 2 && lua.Length > 256 * 1024) throw new InvalidDataException(_file.DocumentError);
        return lua.ToString();
    }

    static void AppendBestUse(StringBuilder lua, TooltipBestUse use)
    {
        lua.Append(", bestUse = { kind = ").Append(Literal(use.Kind));
        if (use.Kind == "craft")
            lua.Append(FormattableString.Invariant($", recipeName = {Literal(use.RecipeName!)}, gainCopper = {use.GainCopper}"));
        lua.Append(" }");
    }

    sealed record TooltipPricesDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope,
        int FreshForSeconds, TooltipPriceRow[] Items, LastTradeRow[]? LastTrades = null);
    sealed record TooltipPriceRow(int ItemId, long Copper, long ObservedAt, string Source, int Scans, int Days, bool WarmingUp, TooltipBestUse? BestUse = null);
    sealed record TooltipBestUse(string Kind, string? RecipeName = null, long? GainCopper = null);
    sealed record LastTradeRow(int ItemId, long UnitCopper, string Kind, long RecordedAt);
}
