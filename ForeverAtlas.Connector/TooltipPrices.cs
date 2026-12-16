// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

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
        document.FreshForSeconds % 3600 == 0 && IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        MatchesScope(document.Scope, settings.WorkspaceId, settings.TooltipPricesScope) &&
        Plain(document.Scope.AccountAlias, 120) && Plain(document.Scope.CharacterKey, 120) &&
        Plain(document.Scope.Market, 120) && Plain(document.Scope.Build, 40) &&
        document.Items.All(row => IsValidRow(row, document.GeneratedAt)) &&
        document.Items.DistinctBy(row => row.ItemId).Count() == document.Items.Length &&
        ValidLastTrades(document.LastTrades, document.GeneratedAt);

    static bool IsValidRow(TooltipPriceRow? row, long generatedAt) =>
        row is { ItemId: > 0, Copper: > 0 and <= MaximumExactInteger, Source: "own-scan", ObservedAt: > 0, Scans: >= 0, Days: >= 0 } &&
        row.ObservedAt <= generatedAt && (row.Scans == 0) == (row.Days == 0) && (row.WarmingUp || (row.Scans >= 3 && row.Days >= 3));

    static bool ValidLastTrades(LastTradeRow[]? rows, long generatedAt) => rows is null ||
        (rows.Length <= MaximumItems && rows.All(row => row is
            { ItemId: > 0, UnitCopper: > 0 and <= MaximumExactInteger, Kind: "sold" or "bought", RecordedAt: > 0 } && row.RecordedAt <= generatedAt) &&
            rows.DistinctBy(row => row.ItemId).Count() == rows.Length);

    static string Render(TooltipPricesDocument document)
    {
        var lua = AppendScope(_file.OpenTable(document.GeneratedAt, document.ExpiresAt), document.Scope);
        lua.Append(FormattableString.Invariant($"freshForSeconds = {document.FreshForSeconds}, items = {{\n"));
        foreach (var row in document.Items.OrderBy(row => row.ItemId))
        {
            lua.AppendLine(FormattableString.Invariant($"    {{ itemId = {row.ItemId}, copper = {row.Copper}, observedAt = {row.ObservedAt}, source = {Literal(row.Source)}, scans = {row.Scans}, days = {row.Days}, warmingUp = {(row.WarmingUp ? "true" : "false")} }},"));
        }
        lua.Append("  }");
        if (document.LastTrades is { } lastTrades)
        {
            lua.Append(", lastTrades = {\n");
            foreach (var row in lastTrades.OrderBy(row => row.ItemId))
                lua.AppendLine(FormattableString.Invariant($"    {{ itemId = {row.ItemId}, unitCopper = {row.UnitCopper}, kind = {Literal(row.Kind)}, recordedAt = {row.RecordedAt} }},"));
            lua.Append("  }");
        }
        return lua.Append("\n}\n").ToString();
    }

    sealed record TooltipPricesDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope,
        int FreshForSeconds, TooltipPriceRow[] Items, LastTradeRow[]? LastTrades = null);
    sealed record TooltipPriceRow(int ItemId, long Copper, long ObservedAt, string Source, int Scans, int Days, bool WarmingUp);
    sealed record LastTradeRow(int ItemId, long UnitCopper, string Kind, long RecordedAt);
}
