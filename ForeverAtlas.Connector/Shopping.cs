using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal sealed record ShoppingDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, ShoppingItem[] Items);
internal sealed record ShoppingItem(int ItemId, string Name, long Quantity, [property: JsonRequired] long ObservedQuantity,
    long? ObservedBagQuantity, long? MaxUnitPriceCopper, string Source);

internal static class Shopping
{
    const long MaxUnixSecond = 253402300799;
    const long MaxSafeInteger = 9007199254740991;
    static readonly GeneratedAddonFile _file = new(
        "Generated/Shopping.lua", "ForeverAtlasShopping",
        "The Forever Atlas manifest does not declare the generated shopping file.",
        "Use a current schema-1 document matching the configured shopping scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<ShoppingDocument>(settings, settings.ShoppingInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(ShoppingDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= 300, Scope.Market: "shopping", ExpiresAt: <= MaxUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= 6 * 60 * 60 &&
        MatchesScope(document.Scope, settings.WorkspaceId, settings.ShoppingScope) &&
        Plain(document.Scope.AccountAlias, 120) && Plain(document.Scope.CharacterKey, 120) && Plain(document.Scope.Build, 40) &&
        document.Items.All(ValidItem) && document.Items.Select(item => item.ItemId).Distinct().Count() == document.Items.Length;

    static bool ValidItem(ShoppingItem item) => item is
    {
        ItemId: > 0, Quantity: > 0 and <= MaxSafeInteger, ObservedQuantity: >= 0 and <= MaxSafeInteger,
        MaxUnitPriceCopper: null or >= 0 and <= MaxSafeInteger, Source: "workshop-character" or "workshop-workspace"
    } && (item.ObservedBagQuantity is not { } bags || bags >= 0 && bags <= item.ObservedQuantity) && Plain(item.Name, 180);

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

    static string Render(ShoppingDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope);
        foreach (var item in document.Items.OrderBy(item => item.ItemId))
        {
            lua.Append(FormattableString.Invariant($"  {{ itemId = {item.ItemId}, name = {Literal(item.Name)}, quantity = {item.Quantity}, observedQuantity = {item.ObservedQuantity}, source = {Literal(item.Source)}"));
            if (item.ObservedBagQuantity is { } bags) lua.Append(FormattableString.Invariant($", observedBagQuantity = {bags}"));
            if (item.MaxUnitPriceCopper is { } price) lua.Append(FormattableString.Invariant($", maxUnitPriceCopper = {price}"));
            lua.Append(" },\n");
        }
        return lua.Append("} }\n").ToString();
    }
}
