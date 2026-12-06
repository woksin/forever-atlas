using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using static ForeverAtlas.Connector.GeneratedAddonFile;

namespace ForeverAtlas.Connector;

internal sealed record AgendaDocument(int Schema, long GeneratedAt, long ExpiresAt, RecommendationScope Scope, AgendaItem[] Items,
    AgendaCharacter[]? Characters = null, string? EncounterPrep = null);
internal sealed record AgendaItem(string Kind, string Label, long At, string Status, string Source,
    string? CharacterDigest = null, long? EvidenceAt = null);
internal sealed record AgendaCharacter(string Digest, string Name, AgendaChecklistRow[] Checklist);
internal sealed record AgendaChecklistRow(string Kind, long? EvidenceAt, [property: JsonRequired] bool Stale,
    string? Label, long? At, int? Free, int? Total);

internal static class Agenda
{
    const long MaxUnixSecond = 253402300799;
    const int MaxRows = 200;
    const int MaxChecklistRows = 100;
    const int MaxLuaBytes = 1024 * 1024;
    static readonly GeneratedAddonFile _file = new(
        "Generated/Agenda.lua", "ForeverAtlasAgenda",
        "The Forever Atlas manifest does not declare the generated agenda file.",
        "Use a current schema-1 or schema-2 document matching the configured agenda scope and limits.");

    internal static Task<bool> Write(ConnectorSettings settings, string input, CancellationToken cancellationToken) =>
        _file.Write<AgendaDocument>(settings, settings.AgendaInputRoot, input,
            (document, now) => IsValid(document, settings, now), Render, cancellationToken);

    static bool IsValid(AgendaDocument? document, ConnectorSettings settings, long now)
    {
        if (document is not { Schema: 1 or 2, Items.Length: <= MaxRows, Scope.Market: "agenda", ExpiresAt: <= MaxUnixSecond }) return false;
        if (!HasCurrentTimestamps(document.GeneratedAt, document.ExpiresAt, now) || !ValidScope(document.Scope, settings)) return false;
        if (!document.Items.All(item => ValidItem(item, document.GeneratedAt))) return false;

        return document.Schema == 2 ? ValidV2(document) : document.Characters is null && document.EncounterPrep is null && document.Items.All(IsV1Item);
    }

    static bool ValidScope(RecommendationScope scope, ConnectorSettings settings) =>
        MatchesScope(scope, settings.WorkspaceId, settings.AgendaScope) && Plain(scope.AccountAlias, 120) &&
        Plain(scope.CharacterKey, 120) && Plain(scope.Build, 40);

    static bool IsV1Item(AgendaItem item) => item is { Kind: not "timer-due", CharacterDigest: null, EvidenceAt: null };

    static bool ValidV2(AgendaDocument document)
    {
        if (document.EncounterPrep is { } line && !Plain(line, 120)) return false;
        if (document.Characters is not { Length: >= 1 and <= MaxRows }) return false;
        var digests = new HashSet<string>(StringComparer.Ordinal);
        var rows = 0;
        foreach (var character in document.Characters)
        {
            if (!ValidCharacter(character, document.GeneratedAt) || !digests.Add(character.Digest)) return false;
            rows += character.Checklist.Length;
            if (rows > MaxChecklistRows || rows + document.Items.Length > MaxRows) return false;
        }
        var paired = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(document.Scope.CharacterKey)))[..32];
        return digests.Contains(paired) && document.Items.All(item => ValidEvidence(item.EvidenceAt, document.GeneratedAt) &&
            (item.CharacterDigest is { } digest ? digests.Contains(digest) : item.Kind is "reminder" or "gold-goal"));
    }

    static bool ValidCharacter(AgendaCharacter character, long generated) =>
        character is { Checklist.Length: <= 8 } && IsDigest(character.Digest) && Plain(character.Name, 120) &&
        character.Checklist.All(row => ValidChecklist(row, generated));

    static bool IsDigest(string? value) => value is { Length: 32 } && value.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

    static bool ValidEvidence(long? at, long generated) => at is null || (at > 0 && at <= generated);

    static bool ValidItem(AgendaItem item, long generated) => item is not null && item.At > generated && item.At <= MaxUnixSecond &&
        ValidStatus(item.Kind, item.Status) && Plain(item.Label, 180) && Plain(item.Source, 120);

    static bool ValidStatus(string kind, string status) => (kind, status) switch
    {
        ("profession-cooldown" or "timer-due", "not-ready") or ("lockout-reset", "locked") or ("mail-expiry", "upcoming" or "stale") or
        ("reminder", "upcoming" or "snoozed") or ("gold-goal", "scheduled") => true,
        _ => false
    };

    static bool ValidChecklist(AgendaChecklistRow row, long generated) => row is not null && ValidEvidence(row.EvidenceAt, generated) &&
        (row.Kind switch
        {
            "cooldown" or "cooldown-inferred" or "timer" or "timer-inferred" or "reminder" or "today" or "today-verify" =>
                Plain(row.Label, 180) && row.At is null && row.Free is null && row.Total is null,
            "repair" or "bags-unknown" => row.Label is null && row.At is null && row.Free is null && row.Total is null,
            "mail" => row.Label is null && row.At is > 0 and <= MaxUnixSecond && row.Free is null && row.Total is null,
            "bags" => row.Label is null && row.At is null && row.Total is > 0 and <= 3840 && row.Free >= 0 && row.Free <= row.Total,
            _ => false
        });

    static string Render(AgendaDocument document)
    {
        var lua = _file.OpenTable(document.GeneratedAt, document.ExpiresAt, document.Scope, document.Schema);
        foreach (var item in document.Items.OrderBy(item => item.At))
        {
            lua.Append(FormattableString.Invariant($"  {{ kind = {Literal(item.Kind)}, label = {Literal(item.Label)}, at = {item.At}, status = {Literal(item.Status)}, source = {Literal(item.Source)}"));
            if (item.CharacterDigest is { } digest) lua.Append(", characterDigest = ").Append(Literal(digest));
            if (item.EvidenceAt is { } evidence) lua.Append(FormattableString.Invariant($", evidenceAt = {evidence}"));
            lua.Append(" },\n");
        }
        if (document.Characters is { } characters) AppendCharacters(lua, characters);
        if (document.EncounterPrep is { } line) lua.Append("}, encounterPrep = ").Append(Literal(line));
        else lua.Append('}');
        lua.Append(" }\n");
        // The renderer emits ASCII only, including for non-ASCII input text.
        if (lua.Length > MaxLuaBytes) throw new InvalidDataException("The generated agenda exceeds the supported size.");
        return lua.ToString();
    }

    static void AppendCharacters(StringBuilder lua, AgendaCharacter[] characters)
    {
        lua.Append("}, characters = {\n");
        foreach (var character in characters)
        {
            lua.Append("  { digest = ").Append(Literal(character.Digest))
                .Append(", name = ").Append(Literal(character.Name)).Append(", checklist = {\n");
            foreach (var row in character.Checklist)
            {
                lua.Append("    { kind = ").Append(Literal(row.Kind)).Append(", stale = ").Append(row.Stale ? "true" : "false");
                if (row.Label is { } label) lua.Append(", label = ").Append(Literal(label));
                if (row.At is { } at) lua.Append(FormattableString.Invariant($", at = {at}"));
                if (row.EvidenceAt is { } evidence) lua.Append(FormattableString.Invariant($", evidenceAt = {evidence}"));
                if (row.Free is { } free) lua.Append(FormattableString.Invariant($", free = {free}, total = {row.Total}"));
                lua.Append(" },\n");
            }
            lua.Append("  } },\n");
        }
    }
}
