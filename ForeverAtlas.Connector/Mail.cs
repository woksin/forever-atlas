using System.Globalization;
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
        "Use a current schema-1 document matching the configured mail scope and limits.");

    internal static Task Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<MailDocument>(settings, settings.MailInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(MailDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= 300, Scope.Market: "mail", ExpiresAt: <= MaxUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) && document.ExpiresAt - document.GeneratedAt <= 6 * 3600 &&
        MatchesScope(document.Scope, settings.WorkspaceId, settings.MailScope) &&
        Plain(document.Scope.AccountAlias, 120) && Plain(document.Scope.CharacterKey, 120) && Plain(document.Scope.Build, 40) &&
        ValidItems(document.Items);

    static bool ValidItems(MailItem[] items) =>
        items.All(ValidItem) && items.Select(item => (item.ItemId, item.Status)).Distinct().Count() == items.Length;

    static bool ValidItem(MailItem? item) =>
        item is { ItemId: > 0, Quantity: > 0 and <= MaxSafeInteger, Status: "ready" or "bound" or "binding-unknown" } &&
        Plain(item.Name, 180) && Plain(item.Destination, 120);

    static bool Plain(string? value, int limit)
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

    static string Render(MailDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope);
        foreach (var item in document.Items)
        {
            lua.Append(FormattableString.Invariant($"  {{ destination = {Literal(item.Destination)}, itemId = {item.ItemId}, name = {Literal(item.Name)}, quantity = {item.Quantity}, status = {Literal(item.Status)} }},\n"));
        }
        return lua.Append("} }\n").ToString();
    }

    sealed record MailDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, MailItem[] Items);
    sealed record MailItem(string Destination, int ItemId, string Name, long Quantity, string Status);
}
