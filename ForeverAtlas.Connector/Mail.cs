using System.Text;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal static class Mail
{
    const long MaxUnixSecond = 253402300799;
    const long MaxSafeInteger = 9007199254740991;
    static readonly GeneratedAddonFile _file = new(
        "Generated/Mail.lua", "ForeverAtlasMail",
        "The Forever Atlas manifest does not declare the generated mail file.",
        "Use a current schema-1 or schema-2 document matching the configured mail scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<MailDocument>(settings, settings.MailInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(MailDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= 300, Scope.Market: "mail", ExpiresAt: <= MaxUnixSecond } &&
        document.Schema is 1 or 2 && HasCurrentTimestamps(document.GeneratedAt, document.ExpiresAt, now) &&
        document.ExpiresAt - document.GeneratedAt <= 6 * 3600 && ValidScope(document.Scope, settings) && ValidItems(document.Items, document.Schema);

    static bool ValidScope(RecommendationScope scope, ConnectorSettings settings) =>
        MatchesScope(scope, settings.WorkspaceId, settings.MailScope) && Plain(scope.AccountAlias, 120) &&
        Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40);

    static bool ValidItems(MailItem[] items, int schema) =>
        items.All(item => ValidItem(item, schema)) && items.Select(item => (item.ItemId, item.Status)).Distinct().Count() == items.Length;

    static bool ValidItem(MailItem? item, int schema) =>
        item is { ItemId: > 0, Quantity: > 0 and <= MaxSafeInteger } && Plain(item.Name, 180) && Plain(item.Destination, 120) &&
        (item.Status is "ready" or "bound" or "binding-unknown" || (schema == 2 && item.Status == "reserve-held")) &&
        (schema == 1 ? item is { KeepReason: null, KeepNote: null, PlanName: null, NeededByPlan: null, SentFromBags: null } : ValidDetails(item));

    static bool ValidDetails(MailItem item) =>
        ValidKeep(item) && (item.SentFromBags is null or (> 0 and <= MaxSafeInteger)) &&
        (item.NeededByPlan is null or (>= 0 and <= MaxSafeInteger)) &&
        (item.PlanName is null || (item.NeededByPlan is not null && Plain(item.PlanName, 64)));

    static bool ValidKeep(MailItem item) =>
        (item.KeepReason is null or "rule" or "reserve" or "restock") &&
        (item.Status != "reserve-held" || item.KeepReason == "reserve") &&
        (item.KeepNote is null || (item.KeepReason == "reserve" && Plain(item.KeepNote, 111)));

    static string Render(MailDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope, document.Schema);
        foreach (var item in document.Items)
        {
            lua.Append(FormattableString.Invariant($"  {{ destination = {Literal(item.Destination)}, itemId = {item.ItemId}, name = {Literal(item.Name)}, quantity = {item.Quantity}, status = {Literal(item.Status)}"));
            AppendText(lua, "keepReason", item.KeepReason);
            AppendText(lua, "keepNote", item.KeepNote);
            AppendText(lua, "planName", item.PlanName);
            AppendQuantity(lua, "neededByPlan", item.NeededByPlan);
            AppendQuantity(lua, "sentFromBags", item.SentFromBags);
            lua.Append(" },\n");
        }
        return lua.Append("} }\n").ToString();
    }

    static void AppendText(StringBuilder lua, string key, string? value)
    {
        if (value is not null) lua.Append($", {key} = {Literal(value)}");
    }

    static void AppendQuantity(StringBuilder lua, string key, long? value)
    {
        if (value is not null) lua.Append(FormattableString.Invariant($", {key} = {value.Value}"));
    }

    sealed record MailDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, MailItem[] Items);
    sealed record MailItem(string Destination, int ItemId, string Name, long Quantity, string Status, string? KeepReason = null,
        string? KeepNote = null, string? PlanName = null, long? NeededByPlan = null, long? SentFromBags = null);
}
