using System.Globalization;
using System.Text;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class Sell
{
    const long MaxUnixSecond = 253402300799;
    const long MaxSafeInteger = 9007199254740991;
    static readonly GeneratedAddonFile _file = new(
        "Generated/Sell.lua", "ForeverAtlasSell",
        "The Forever Atlas manifest does not declare the generated sell file.",
        "Use a current schema-1 document matching the configured sell scope and limits.");

    internal static Task Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<SellDocument>(settings, settings.SellInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(SellDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= 300, Scope.Market: "sell", ExpiresAt: <= MaxUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= 6 * 60 * 60 &&
        MatchesScope(document.Scope, settings.WorkspaceId, settings.SellScope) &&
        Plain(document.Scope.AccountAlias, 120) && Plain(document.Scope.CharacterKey, 120) && Plain(document.Scope.Build, 40) &&
        document.Items.All(ValidItem) && document.Items.Select(item => (item.ItemId, item.Action)).Distinct().Count() == document.Items.Length;

    static bool ValidItem(SellItem item) => item is
    {
        ItemId: > 0, Quantity: > 0 and <= MaxSafeInteger, UnitCopper: > 0 and <= MaxSafeInteger, Action: "post" or "vendor"
    } && Plain(item.Name, 180);

    static bool Plain(string value, int limit)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > limit) return false;
        foreach (var rune in value.EnumerateRunes())
        {
            if (rune.Value == '|' || Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or
                UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)
                return false;
        }
        return true;
    }

    static string Render(SellDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope);
        foreach (var item in document.Items.OrderBy(item => item.Action, StringComparer.Ordinal).ThenBy(item => item.ItemId))
            lua.Append(FormattableString.Invariant($"  {{ itemId = {item.ItemId}, name = {Literal(item.Name)}, quantity = {item.Quantity}, action = {Literal(item.Action)}, unitCopper = {item.UnitCopper} }},\n"));
        return lua.Append("} }\n").ToString();
    }

    sealed record SellDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, SellItem[] Items);
    sealed record SellItem(int ItemId, string Name, long Quantity, string Action, long UnitCopper);
}
