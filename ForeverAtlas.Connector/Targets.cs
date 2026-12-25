using System.Text;
using System.Text.Json.Serialization;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class Targets
{
    const int MaxLifetimeSeconds = 86400;
    const long MaxUnixSecond = 253402300799;
    static readonly GeneratedAddonFile _file = new(
        "Generated/Targets.lua", "ForeverAtlasTargets",
        "The Forever Atlas manifest does not declare the generated targets file.",
        "Use a current schema-1 document matching the configured targets scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<TargetsDocument>(settings, settings.TargetsInputRoot, input,
            (document, now) => IsValid(document, scope => MatchesScope(scope, settings.WorkspaceId, settings.TargetsScope), now), Render, cancellationToken);

    internal static Task<bool> Write(ConnectorSettings settings, ReadOnlyMemory<byte> json, ExpectedScope expected, CancellationToken cancellationToken) =>
        _file.Write<TargetsDocument>(settings, json, expected, IsValid, Render, cancellationToken);

    static bool IsValid(TargetsDocument? document, Predicate<RecommendationScope?> matchesScope, long now) =>
        document is { Restock.Length: <= 100, Drops.Length: <= 300, ExpiresAt: <= MaxUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= MaxLifetimeSeconds && ValidScope(document.Scope, matchesScope) &&
        document.Restock.All(ValidRestock) && document.Restock.Select(row => row.ItemId).Distinct().Count() == document.Restock.Length &&
        document.Drops.All(ValidDrop) && ValidWanted(document.Wanted);

    static bool ValidWanted(int[]? wanted) => wanted is null ||
        (wanted.Length <= 500 && wanted.All(id => id > 0) && wanted.Distinct().Count() == wanted.Length);

    static bool ValidScope(RecommendationScope? scope, Predicate<RecommendationScope?> matchesScope) =>
        scope is { Market: "targets" } && matchesScope(scope) &&
        Plain(scope.AccountAlias, 120) && Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40);

    static bool ValidRestock(RestockRow? row) =>
        row is { ItemId: > 0, TargetQuantity: > 0 and <= 1_000_000 } && Plain(row.Name, 180);

    static bool ValidDrop(DropRow? row) =>
        row is { ItemId: > 0, Attempts: >= 0, UserEstimatedChance: null or (> 0 and <= 1) } && Plain(row.Name, 180);

    static string Render(TargetsDocument document)
    {
        var lua = AppendScope(_file.OpenTable(document.GeneratedAt, document.ExpiresAt), document.Scope).Append("restock = {\n");
        foreach (var row in document.Restock.OrderBy(row => row.ItemId))
            lua.Append(FormattableString.Invariant($"  {{ itemId = {row.ItemId}, name = {Literal(row.Name)}, targetQuantity = {row.TargetQuantity} }},\n"));
        lua.Append("}, drops = {\n");
        foreach (var row in document.Drops)
        {
            lua.Append(FormattableString.Invariant($"  {{ itemId = {row.ItemId}, name = {Literal(row.Name)}, attempts = {row.Attempts}"));
            if (row.UserEstimatedChance is { } chance) lua.Append(FormattableString.Invariant($", userEstimatedChance = {chance:R}"));
            lua.Append(" },\n");
        }
        lua.Append('}');
        if (document.Wanted is { } wanted) AppendWanted(lua, wanted);
        return lua.Append(" }\n").ToString();
    }

    static void AppendWanted(StringBuilder lua, int[] wanted)
    {
        lua.Append(", wanted = {\n");
        foreach (var id in wanted.Order()) lua.Append(FormattableString.Invariant($"  {id},\n"));
        lua.Append('}');
    }

    [JsonNumberHandling(JsonNumberHandling.Strict)]
    sealed record TargetsDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, RestockRow[] Restock, DropRow[] Drops, int[]? Wanted = null);

    [JsonNumberHandling(JsonNumberHandling.Strict)]
    sealed record RestockRow(int ItemId, string Name, int TargetQuantity);

    [JsonNumberHandling(JsonNumberHandling.Strict)]
    sealed record DropRow(int ItemId, string Name, [property: JsonRequired] int Attempts, double? UserEstimatedChance);
}
