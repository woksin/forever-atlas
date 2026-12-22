using System.Text.Json.Serialization;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class LevelSplits
{
    const int MaximumLevel = 1000;
    const int LifetimeSeconds = 86400;
    const long MaximumUnixSecond = 253402300799;
    const long MaximumExactInteger = 9_007_199_254_740_991;
    static readonly GeneratedAddonFile _file = new(
        "Generated/LevelSplits.lua", "ForeverAtlasLevelSplits",
        "The Forever Atlas manifest does not declare the generated level splits file.",
        "Use a current schema-1 document matching the configured level splits scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<LevelSplitsDocument>(settings, settings.LevelSplitsInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(LevelSplitsDocument? document, ConnectorSettings settings, long now) =>
        document is { Splits.Length: <= MaximumLevel, ExpiresAt: <= MaximumUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) && document.ExpiresAt - document.GeneratedAt <= LifetimeSeconds &&
        ValidScope(document.Scope, settings) && document.Splits.All(ValidSplit) &&
        document.Splits.Select(row => row.Level).Distinct().Count() == document.Splits.Length;

    static bool ValidScope(RecommendationScope? scope, ConnectorSettings settings) =>
        scope is { Market: "level-splits" } && MatchesScope(scope, settings.WorkspaceId, settings.LevelSplitsScope) &&
        Plain(scope.AccountAlias, 120) && Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40);

    static bool ValidSplit(LevelSplitRow? row) => row is { Level: >= 1 and <= MaximumLevel, BestSeconds: >= 0 and <= MaximumExactInteger };

    static string Render(LevelSplitsDocument document)
    {
        var lua = AppendScope(_file.OpenTable(document.GeneratedAt, document.ExpiresAt), document.Scope).Append("splits = {\n");
        foreach (var row in document.Splits)
        {
            lua.Append(FormattableString.Invariant($"    {{ level = {row.Level}, bestSeconds = {row.BestSeconds} }},\n"));
        }
        return lua.Append("  }\n}\n").ToString();
    }

    sealed record LevelSplitsDocument([property: JsonRequired] int Schema, [property: JsonRequired] long GeneratedAt,
        [property: JsonRequired] long ExpiresAt, [property: JsonRequired] RecommendationScope Scope, [property: JsonRequired] LevelSplitRow[] Splits);

    sealed record LevelSplitRow([property: JsonRequired] int Level, [property: JsonRequired] long BestSeconds);
}
