using System.Text.Json.Serialization;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class Route
{
    const int MaxWaypoints = 300;
    const int MaxLifetimeSeconds = 86400;
    const long MaxUnixSecond = 253402300799;
    static readonly GeneratedAddonFile _file = new(
        "Generated/Route.lua", "ForeverAtlasRoute",
        "The Forever Atlas manifest does not declare the generated route file.",
        "Use a current schema-1 route matching the configured workspace and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<RouteDocument>(settings, settings.RouteInputRoot, input,
            (document, now) => IsValid(document, settings.WorkspaceId, now), Render, cancellationToken);

    static bool IsValid(RouteDocument? document, Guid workspaceId, long now) =>
        document is { Waypoints.Length: > 0 and <= MaxWaypoints, Scope: { } scope, ExpiresAt: <= MaxUnixSecond } &&
        workspaceId != Guid.Empty && scope.WorkspaceId == workspaceId &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= MaxLifetimeSeconds && document.Waypoints.All(ValidWaypoint);

    static bool ValidWaypoint(RouteWaypoint? waypoint) =>
        waypoint is { MapId: > 0, X: >= 0 and <= 1, Y: >= 0 and <= 1, Label.Length: > 0 and <= 96 } &&
        !string.IsNullOrWhiteSpace(waypoint.Label) && waypoint.Label.All(character => character is >= ' ' and <= '~' and not '|');

    static string Render(RouteDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt);
        lua.Append("  scope = { workspaceId = ").Append(Literal(document.Scope.WorkspaceId.ToString("D"))).Append(" }, waypoints = {\n");
        foreach (var waypoint in document.Waypoints)
            lua.Append(FormattableString.Invariant($"  {{ mapId = {waypoint.MapId}, x = {waypoint.X:R}, y = {waypoint.Y:R}, label = {Literal(waypoint.Label)} }},\n"));
        return lua.Append("} }\n").ToString();
    }

    [JsonNumberHandling(JsonNumberHandling.Strict)]
    sealed record RouteDocument(int Schema, long GeneratedAt, long ExpiresAt, RouteScope Scope, RouteWaypoint[] Waypoints);

    sealed record RouteScope(Guid WorkspaceId);

    [JsonNumberHandling(JsonNumberHandling.Strict)]
    sealed record RouteWaypoint(int MapId, double? X, double? Y, string Label);
}
