using System.Text.Json.Serialization;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class FarmPace
{
    const int MaximumRoutes = 106;
    const int MaximumNameLength = 80;
    const int LifetimeSeconds = 86400;
    const long MaximumUnixSecond = 253402300799;
    const long MaximumExactInteger = 9_007_199_254_740_991;
    static readonly GeneratedAddonFile _file = new(
        "Generated/FarmPace.lua", "ForeverAtlasFarmPace",
        "The Forever Atlas manifest does not declare the generated farm pace file.",
        "Use a current schema-1 document matching the configured farm pace scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<FarmPaceDocument>(settings, settings.FarmPaceInputRoot, input,
            (document, now) => IsValid(document, scope => MatchesScope(scope, settings.WorkspaceId, settings.FarmPaceScope), now), Render, cancellationToken);

    internal static Task<bool> Write(ConnectorSettings settings, ReadOnlyMemory<byte> json, ExpectedScope expected, CancellationToken cancellationToken) =>
        _file.Write<FarmPaceDocument>(settings, json, expected, IsValid, Render, cancellationToken);

    static bool IsValid(FarmPaceDocument? document, Predicate<RecommendationScope?> matchesScope, long now) =>
        document is { Routes.Length: <= MaximumRoutes, ExpiresAt: <= MaximumUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) && document.ExpiresAt - document.GeneratedAt <= LifetimeSeconds &&
        ValidScope(document.Scope, matchesScope) && document.Routes.All(ValidRoute) &&
        document.Routes.Select(route => route.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == document.Routes.Length;

    static bool ValidScope(RecommendationScope? scope, Predicate<RecommendationScope?> matchesScope) =>
        scope is { Market: "farm-pace" } && matchesScope(scope) &&
        Plain(scope.AccountAlias, 120) && Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40);

    static bool ValidRoute(FarmPaceRow? row) => row is { MedianCopperPerHour: >= -MaximumExactInteger, BestCopperPerHour: <= MaximumExactInteger } &&
        row.MedianCopperPerHour <= row.BestCopperPerHour && Plain(row.Name, MaximumNameLength);

    static string Render(FarmPaceDocument document)
    {
        var lua = AppendScope(_file.OpenTable(document.GeneratedAt, document.ExpiresAt), document.Scope).Append("routes = {\n");
        foreach (var row in document.Routes)
        {
            lua.Append(FormattableString.Invariant($"    {{ name = {Literal(row.Name)}, bestCopperPerHour = {row.BestCopperPerHour}, medianCopperPerHour = {row.MedianCopperPerHour} }},\n"));
        }
        return lua.Append("  }\n}\n").ToString();
    }

    sealed record FarmPaceDocument([property: JsonRequired] int Schema, [property: JsonRequired] long GeneratedAt,
        [property: JsonRequired] long ExpiresAt, [property: JsonRequired] RecommendationScope Scope, [property: JsonRequired] FarmPaceRow[] Routes);

    sealed record FarmPaceRow([property: JsonRequired] string Name, [property: JsonRequired] long BestCopperPerHour,
        [property: JsonRequired] long MedianCopperPerHour);
}
