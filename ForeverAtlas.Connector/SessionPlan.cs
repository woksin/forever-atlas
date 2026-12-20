using System.Text.Json.Serialization;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class SessionPlan
{
    const int MaximumSteps = 8;
    const int MaximumTitleLength = 80;
    const int MaximumMinutes = 1440;
    const int LifetimeSeconds = 21600;
    const long MaximumUnixSecond = 253402300799;
    static readonly GeneratedAddonFile _file = new(
        "Generated/SessionPlan.lua", "ForeverAtlasSessionPlan",
        "The Forever Atlas manifest does not declare the generated session plan file.",
        "Use a current schema-1 document matching the configured session plan scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<SessionPlanDocument>(settings, settings.SessionPlanInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(SessionPlanDocument? document, ConnectorSettings settings, long now) =>
        document is { Steps.Length: > 0 and <= MaximumSteps, ExpiresAt: <= MaximumUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) && document.ExpiresAt - document.GeneratedAt <= LifetimeSeconds &&
        ValidScope(document.Scope, settings) && document.Steps.All(ValidStep);

    static bool ValidScope(RecommendationScope? scope, ConnectorSettings settings) =>
        scope is not null && MatchesScope(scope, settings.WorkspaceId, settings.SessionPlanScope) &&
        Plain(scope.AccountAlias, 120) && Plain(scope.CharacterKey, 120) && Plain(scope.Market, 120) && Plain(scope.Build, 40);

    static bool ValidStep(SessionPlanRow? row) => row is { StartMinute: >= 0 and < MaximumMinutes, Minutes: > 0 } &&
        row.Minutes <= MaximumMinutes - row.StartMinute && Plain(row.Title, MaximumTitleLength);

    static string Render(SessionPlanDocument document)
    {
        var lua = AppendScope(_file.OpenTable(document.GeneratedAt, document.ExpiresAt), document.Scope).Append("steps = {\n");
        foreach (var row in document.Steps.OrderBy(step => step.StartMinute))
        {
            lua.Append("    { title = ").Append(Literal(row.Title))
                .Append(FormattableString.Invariant($", startMinute = {row.StartMinute}, minutes = {row.Minutes} }},\n"));
        }
        return lua.Append("  }\n}\n").ToString();
    }

    sealed record SessionPlanDocument([property: JsonRequired] int Schema, [property: JsonRequired] long GeneratedAt,
        [property: JsonRequired] long ExpiresAt, [property: JsonRequired] RecommendationScope Scope, [property: JsonRequired] SessionPlanRow[] Steps);

    sealed record SessionPlanRow([property: JsonRequired] string Title, [property: JsonRequired] int StartMinute, [property: JsonRequired] int Minutes);
}
