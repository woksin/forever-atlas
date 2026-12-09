using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class CraftQueue
{
    const int MaxSteps = 128;
    const long MaxUnits = 1_000_000_000_000;
    const int LifetimeSeconds = 6 * 3600;
    static readonly GeneratedAddonFile _file = new("Generated/CraftQueue.lua", "ForeverAtlasCraftQueue",
        "That addon version does not declare Generated/CraftQueue.lua.",
        "The craft queue export is invalid, expired or outside the selected scope.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<CraftQueueDocument>(settings, settings.CraftQueueInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(CraftQueueDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= MaxSteps, ExpiresAt: <= 253402300799, Scope: { Market: "craft-queue" } scope } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= LifetimeSeconds && MatchesScope(scope, settings.WorkspaceId, settings.CraftQueueScope) &&
        Plain(scope.AccountAlias, 120) && Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40) && AreValidItems(document.Items);

    static bool AreValidItems(CraftQueueLine[] items)
    {
        var seenFinal = false;
        foreach (var row in items)
        {
            if (row is not { RecipeId: > 0, Crafts: > 0 and <= MaxUnits } || (seenFinal && row.Intermediate) ||
                !(row.Name == string.Empty || Plain(row.Name, 120)) ||
                row is not ({ ItemId: null, Units: null } or { ItemId: > 0, Units: > 0 and <= MaxUnits })) return false;
            seenFinal |= !row.Intermediate;
        }
        return true;
    }

    static string Render(CraftQueueDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope);
        foreach (var row in document.Items)
        {
            lua.Append(FormattableString.Invariant($"    {{ recipeId = {row.RecipeId}, name = {Literal(row.Name)}, crafts = {row.Crafts}, intermediate = "))
                .Append(row.Intermediate ? "true" : "false");
            if (row.ItemId is { } itemId) lua.Append(FormattableString.Invariant($", itemId = {itemId}, units = {row.Units}"));
            lua.Append(" },\n");
        }
        return lua.Append("  }\n}\n").ToString();
    }

    sealed record CraftQueueDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, CraftQueueLine[] Items);
    sealed record CraftQueueLine(int RecipeId, string Name, long Crafts, bool Intermediate, int? ItemId, long? Units);
}
