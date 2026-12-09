using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class SellHints
{
    const int MaximumItems = 100;
    const int LifetimeSeconds = 6 * 3600;
    const long MaximumUnixSecond = 253402300799;
    static readonly GeneratedAddonFile _file = new("Generated/SellHints.lua", "ForeverAtlasSellHints",
        "That addon version does not declare Generated/SellHints.lua.", "The sell hints export is invalid, expired or outside the selected scope.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<SellHintsDocument>(settings, settings.SellHintsInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(SellHintsDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= MaximumItems, ExpiresAt: <= MaximumUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= LifetimeSeconds &&
        IsValidScope(document.Scope, settings) && AreValidItems(document.Items);

    static bool IsValidScope(RecommendationScope? scope, ConnectorSettings settings) =>
        scope is { Market: "sell-hints" } && MatchesScope(scope, settings.WorkspaceId, settings.SellHintsScope) &&
        Plain(scope.AccountAlias, 120) && Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40);

    static bool AreValidItems(SellHint[] items) =>
        items.All(IsValidItem) && items.DistinctBy(row => row.ItemId).Count() == items.Length;

    static bool IsValidItem(SellHint? row) =>
        row is { ItemId: > 0, Band: "below" or "near" or "above", SellThrough: > 0 and <= 1, SampleSize: >= 10 };

    static string Render(SellHintsDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope);
        foreach (var row in document.Items)
        {
            var band = Literal(row.Band);
            lua.AppendLine(FormattableString.Invariant($"    {{ itemId = {row.ItemId}, band = {band}, sellThrough = {row.SellThrough}, sampleSize = {row.SampleSize} }},"));
        }
        return lua.Append("  }\n}\n").ToString();
    }

    sealed record SellHintsDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, SellHint[] Items);
    sealed record SellHint(int ItemId, string Band, decimal SellThrough, int SampleSize);
}
