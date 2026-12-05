using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal sealed record RecommendationDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, RecommendationItem[] Items);
internal sealed record RecommendationScope(Guid WorkspaceId, string AccountAlias, string CharacterKey, string Market, string Build);
internal sealed record RecommendationItem(int ItemId, string Title, string? Note, long? Copper, string? ReasonCode);

internal static class Recommendations
{
    static readonly GeneratedAddonFile _file = new(
        "Generated/Recommendations.lua", "ForeverAtlasRecommendations",
        "The Forever Atlas manifest does not declare the generated recommendations file.",
        "Use a current schema-1 document matching the configured recommendation scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<RecommendationDocument>(settings, settings.RecommendationsInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(RecommendationDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= 200 } && GeneratedAddonFile.IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        GeneratedAddonFile.MatchesScope(document.Scope, settings.WorkspaceId, settings.RecommendationsScope) && document.Items.All(ValidItem);

    static bool ValidItem(RecommendationItem item) => item is { ItemId: > 0, Title.Length: > 0 and <= 180 } &&
        item.Note?.Length is null or <= 600 && item.Copper is null or >= 0 and <= 9007199254740991 &&
        (item.ReasonCode is null || (item.ReasonCode.Length is > 0 and <= 32 &&
            item.ReasonCode.All(value => char.IsAsciiLetterOrDigit(value) || value is '-' or '_')));

    static string Render(RecommendationDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope);
        foreach (var item in document.Items)
        {
            lua.Append(FormattableString.Invariant($"  {{ itemId = {item.ItemId}, title = {Literal(item.Title)}"));
            if (item.Note is not null) lua.Append(", note = ").Append(Literal(item.Note));
            if (item.Copper is { } copper) lua.Append(FormattableString.Invariant($", copper = {copper}"));
            if (item.ReasonCode is not null) lua.Append(", reasonCode = ").Append(Literal(item.ReasonCode));
            lua.Append(" },\n");
        }
        return lua.Append("} }\n").ToString();
    }
}
