using System.Globalization;
using System.Text;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal sealed record AgendaDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, AgendaItem[] Items);
internal sealed record AgendaItem(string Kind, string Label, long At, string Status, string Source);

internal static class Agenda
{
    const long MaxUnixSecond = 253402300799;
    const int MaxLuaBytes = 1024 * 1024;
    static readonly GeneratedAddonFile _file = new(
        "Generated/Agenda.lua", "ForeverAtlasAgenda",
        "The Forever Atlas manifest does not declare the generated agenda file.",
        "Use a current schema-1 document matching the configured agenda scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<AgendaDocument>(settings, settings.AgendaInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(AgendaDocument? document, ConnectorSettings settings, long now) =>
        document is { Items.Length: <= 200, Scope.Market: "agenda", ExpiresAt: <= MaxUnixSecond } &&
        IsCurrent(document.Schema, document.GeneratedAt, document.ExpiresAt, now) &&
        MatchesScope(document.Scope, settings.WorkspaceId, settings.AgendaScope) &&
        Plain(document.Scope.AccountAlias, 120) && Plain(document.Scope.CharacterKey, 120) && Plain(document.Scope.Build, 40) &&
        document.Items.All(item => item is not null && item.At > document.GeneratedAt && item.At <= MaxUnixSecond &&
            ValidStatus(item.Kind, item.Status) && Plain(item.Label, 180) && Plain(item.Source, 120));

    static bool ValidStatus(string kind, string status) => (kind, status) switch
    {
        ("profession-cooldown", "not-ready") or ("lockout-reset", "locked") or ("mail-expiry", "upcoming" or "stale") or
        ("reminder", "upcoming" or "snoozed") or ("gold-goal", "scheduled") => true,
        _ => false
    };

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

    static string Render(AgendaDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope);
        foreach (var item in document.Items.OrderBy(item => item.At))
        {
            lua.Append(FormattableString.Invariant($"  {{ kind = {Literal(item.Kind)}, label = {Literal(item.Label)}, at = {item.At}, status = {Literal(item.Status)}, source = {Literal(item.Source)} }},\n"));
        }
        // The renderer emits ASCII only, including for non-ASCII input text.
        if (lua.Length + 4 > MaxLuaBytes) throw new InvalidDataException("The generated agenda exceeds the supported size.");
        return lua.Append("} }\n").ToString();
    }
}
