using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class Sell
{
    const long MaxUnixSecond = 253402300799;
    const long MaxSafeInteger = 9007199254740991;
    static readonly GeneratedAddonFile _file = new(
        "Generated/Sell.lua", "ForeverAtlasSell",
        "The Forever Atlas manifest does not declare the generated sell file.",
        "Use a current schema-1, schema-2, or schema-3 document matching the configured sell scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<SellDocument>(settings, settings.SellInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(SellDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= 300, Scope.Market: "sell", ExpiresAt: <= MaxUnixSecond } &&
        document.Schema is 1 or 2 or 3 && HasCurrentTimestamps(document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= 6 * 60 * 60 &&
        MatchesScope(document.Scope, settings.WorkspaceId, settings.SellScope) &&
        Plain(document.Scope.AccountAlias, 120) && Plain(document.Scope.CharacterKey, 120) && Plain(document.Scope.Build, 40) &&
        ValidItems(document.Items, document.Schema);

    static bool ValidItems(SellItem[] items, int schema) =>
        items.All(item => ValidItem(item, schema)) && items.Select(item => (item.ItemId, item.Action)).Distinct().Count() == items.Length;

    static bool ValidItem(SellItem? item, int schema) =>
        item is { ItemId: > 0, Quantity: > 0 and <= MaxSafeInteger } && Plain(item.Name, 180) &&
        (item.Action == "keep" ? ValidKeep(item, schema) : ValidPrice(item, schema));

    static bool ValidKeep(SellItem item, int schema) =>
        schema >= 2 && item.UnitCopper is null && Plain(item.Reason, 120) && item.ReasonCode is null && NoPostingRule(item);

    static bool ValidPrice(SellItem item, int schema) =>
        item.Action is "post" or "vendor" && item.UnitCopper is > 0 and <= MaxSafeInteger && item.Reason is null &&
        (schema == 1 ? item.ReasonCode is null && NoPostingRule(item) : ValidReasonCode(item, schema));

    static bool ValidReasonCode(SellItem item, int schema) => item.Action == "post"
        ? item.ReasonCode switch
        {
            "fresh-ask" => NoPostingRule(item),
            "rule-ask" or "rule-normal" when schema == 3 => item is { StackSize: >= 1 and <= 10_000, DurationHours: >= 1 and <= 168 } &&
                item.Quantity % item.StackSize.Value == 0,
            _ => false
        }
        : NoPostingRule(item) && item.ReasonCode is "no-supply" or "beats-net" or "beats-upper-bound";

    static bool NoPostingRule(SellItem item) => item is { StackSize: null, DurationHours: null };

    static string Render(SellDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope, document.Schema);
        foreach (var item in document.Items.OrderBy(item => item.Action, StringComparer.Ordinal).ThenBy(item => item.ItemId))
        {
            lua.Append(FormattableString.Invariant($"  {{ itemId = {item.ItemId}, name = {Literal(item.Name)}, quantity = {item.Quantity}, action = {Literal(item.Action)}"));
            if (item.UnitCopper is { } copper) lua.Append(FormattableString.Invariant($", unitCopper = {copper}"));
            if (item.Reason is { } reason) lua.Append($", reason = {Literal(reason)}");
            if (item.ReasonCode is { } code) lua.Append($", reasonCode = {Literal(code)}");
            if (item.StackSize is { } stack) lua.Append(FormattableString.Invariant($", stackSize = {stack}, durationHours = {item.DurationHours}"));
            lua.Append(" },\n");
        }
        return lua.Append("} }\n").ToString();
    }

    sealed record SellDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, SellItem[] Items);
    sealed record SellItem(int ItemId, string Name, long Quantity, string Action, long? UnitCopper = null, string? Reason = null, string? ReasonCode = null,
        int? StackSize = null, int? DurationHours = null);
}
