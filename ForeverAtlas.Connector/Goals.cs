using System.Text;
using System.Text.Json.Serialization;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class Goals
{
    const int MaxLifetimeSeconds = 86400;
    const long MinUnixSecond = -62135596800;
    const long MaxUnixSecond = 253402300799;
    const long MaxExactInteger = 9007199254740991;
    static readonly GeneratedAddonFile _file = new(
        "Generated/Goals.lua", "ForeverAtlasGoals",
        "The Forever Atlas manifest does not declare the generated goals file.",
        "Use a current schema-1 or schema-2 document matching the configured goals scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<GoalsDocument>(settings, settings.GoalsInputRoot, input,
            (document, now) => IsValid(document, scope => MatchesScope(scope, settings.WorkspaceId, settings.GoalsScope), now), Render, cancellationToken);

    internal static Task<bool> Write(ConnectorSettings settings, ReadOnlyMemory<byte> json, ExpectedScope expected, CancellationToken cancellationToken) =>
        _file.Write<GoalsDocument>(settings, json, expected, IsValid, Render, cancellationToken);

    static bool IsValid(GoalsDocument? document, Predicate<RecommendationScope?> matchesScope, long now) =>
        document is { Goals.Length: <= 200, ExpiresAt: <= MaxUnixSecond } && document.CharacterId != Guid.Empty &&
        document.Schema is 1 or 2 && HasCurrentTimestamps(document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= MaxLifetimeSeconds && ValidScope(document.Scope, matchesScope) &&
        document.Goals.All(ValidGoal) && (document.Schema == 1
            ? document.ItemNeeds is null && document.Goals.All(row => row.ItemId is null)
            : (document.ItemNeeds is null or { Length: <= 500 }) && (document.ItemNeeds?.All(ValidNeed) ?? true));

    static bool ValidNeed(ItemNeed? row) => row is { ItemId: > 0 } && (row.Kind switch
    {
        "keep" => row.Name is null,
        "production" => row.Name is null || Plain(row.Name, 80),
        _ => false
    });

    static bool ValidScope(RecommendationScope? scope, Predicate<RecommendationScope?> matchesScope) =>
        scope is { Market: "goals" } && matchesScope(scope) &&
        Plain(scope.AccountAlias, 120) && Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40);

    static bool ValidGoal(GoalRow? row) => row is
        {
            Owners.Length: <= 20, Hints.Length: <= 5, Deadline: null or (>= MinUnixSecond and <= MaxUnixSecond),
            State: "Unknown" or "Open" or "Reached" or "MarkedDone",
            Measure: "Manual" or "Gold" or "Level" or "Reputation" or "ProfessionSkill" or "ItemsHeld" or "Collection"
        } && Plain(row.Name, 80) && (row.Subject is null || Plain(row.Subject, 80)) &&
        (row.ItemId is null || row is { ItemId: > 0, Measure: "ItemsHeld" }) &&
        ValidProgress(row) && row.Owners.All(ValidOwner) && row.Owners.Select(owner => owner.CharacterId).Distinct().Count() == row.Owners.Length &&
        row.Hints.All(hint => Plain(hint, 160));

    static bool ValidProgress(GoalRow row) =>
        FitsNumber(row.Observed) && FitsNumber(row.Required) && FitsNumber(row.Shortfall) &&
        (row.Shortfall is not null) == (row.Observed is not null && row.Required is not null) &&
        (!row.IsLowerBound || row.Observed is not null);

    static bool ValidOwner(GoalOwner? owner) => owner is not null && owner.CharacterId != Guid.Empty && (owner.Name is null || Plain(owner.Name, 80));

    static bool FitsNumber(long? value) => value is null or (>= 0 and <= MaxExactInteger);

    static string Render(GoalsDocument document)
    {
        var lua = AppendScope(_file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Schema), document.Scope)
            .Append("characterId = ").Append(Literal(document.CharacterId.ToString("D"))).Append(", goals = {\n");
        foreach (var goal in document.Goals) AppendGoal(lua, goal);
        lua.Append("}");
        if (document.ItemNeeds is { } needs)
        {
            lua.Append(", itemNeeds = {\n");
            foreach (var need in needs)
            {
                lua.Append(FormattableString.Invariant($"  {{ itemId = {need.ItemId}, kind = ")).Append(Literal(need.Kind));
                if (need.Name is { } name) lua.Append(", name = ").Append(Literal(name));
                lua.Append(" },\n");
            }
            lua.Append("}");
        }
        return lua.Append(" }\n").ToString();
    }

    static void AppendGoal(StringBuilder lua, GoalRow goal)
    {
        lua.Append("  { name = ").Append(Literal(goal.Name)).Append(", measure = ").Append(Literal(goal.Measure))
            .Append(", state = ").Append(Literal(goal.State))
            .Append(", isLowerBound = ").Append(goal.IsLowerBound ? "true" : "false")
            .Append(", hasMissingObservations = ").Append(goal.HasMissingObservations ? "true" : "false");
        if (goal.Subject is { } subject) lua.Append(", subject = ").Append(Literal(subject));
        AppendNumber(lua, "itemId", goal.ItemId);
        AppendNumber(lua, "observed", goal.Observed);
        AppendNumber(lua, "required", goal.Required);
        AppendNumber(lua, "shortfall", goal.Shortfall);
        AppendNumber(lua, "deadline", goal.Deadline);
        AppendOwners(lua, goal.Owners);
        lua.Append(", hints = {");
        foreach (var hint in goal.Hints) lua.Append(' ').Append(Literal(hint)).Append(',');
        lua.Append(" } },\n");
    }

    static void AppendNumber(StringBuilder lua, string field, long? value)
    {
        if (value is { } number) lua.Append(FormattableString.Invariant($", {field} = {number}"));
    }

    static void AppendOwners(StringBuilder lua, GoalOwner[] owners)
    {
        lua.Append(", owners = {");
        foreach (var owner in owners)
        {
            lua.Append(" { characterId = ").Append(Literal(owner.CharacterId.ToString("D")));
            if (owner.Name is { } name) lua.Append(", name = ").Append(Literal(name));
            lua.Append(" },");
        }
        lua.Append(" }");
    }

    [JsonNumberHandling(JsonNumberHandling.Strict)]
    sealed record GoalsDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, Guid CharacterId, GoalRow[] Goals, ItemNeed[]? ItemNeeds = null);

    [JsonNumberHandling(JsonNumberHandling.Strict)]
    sealed record GoalRow(
        string Name, string Measure, string State, string? Subject, long? Observed, long? Required, long? Shortfall,
        [property: JsonRequired] bool IsLowerBound, [property: JsonRequired] bool HasMissingObservations,
        long? Deadline, GoalOwner[] Owners, string[] Hints, int? ItemId = null);

    sealed record ItemNeed(int ItemId, string Kind, string? Name);

    sealed record GoalOwner(Guid CharacterId, string? Name);
}
