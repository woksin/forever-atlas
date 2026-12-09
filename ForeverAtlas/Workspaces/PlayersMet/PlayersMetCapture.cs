using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.SavedVariables;

namespace ForeverAtlas.Workspaces.PlayersMet;

public sealed record GroupEncounter(string Name, string Realm, string? Class, int? Level, string? Place, long JoinedAt, long? LeftAt);
public sealed record PlayersMetRow(long Id, GroupEncounter Encounter);

internal sealed record PlayersMetCapture(string BatchId, GroupEncounter[] Encounters)
{
    const int MaxObservations = 1_000;

    internal static (PlayersMetCapture? Capture, string? Refusal) Read(IReadOnlyDictionary<string, LuaValue> assignments)
    {
        if (!assignments.TryGetValue(AtlasPrivateSavedVariables.Assignment, out var value) || value is not LuaTable table ||
            table.Entries.Count == 0 || !assignments.ContainsKey("ForeverAtlasDB")) return (null, null);
        if (table.Entries.Count > MaxObservations)
            return (null, $"A Players Met upload may contain at most {MaxObservations} observations.");
        var export = ForeverAtlasSavedVariablesNormalizer.Normalize(assignments).AccountExport;
        return export is null ? (null, null) : (new PlayersMetCapture(export.BatchId, [.. table.Entries
            .Select(entry => entry.Value is LuaTable row ? ReadEncounter(row) : null).OfType<GroupEncounter>()]), null);
    }

    static GroupEncounter? ReadEncounter(LuaTable row)
    {
        if (row.Entries.Count is < 3 or > 7 || Text(row, "name", 48) is not { } name || Text(row, "realm", 96) is not { } realm ||
            Whole(row, "joinedAt") is not { } joined || joined is <= 0 or > 253402300799) return null;
        var left = Whole(row, "leftAt");
        if (left < joined || left > 253402300799) return null;
        var level = Whole(row, "level");
        return new(name, realm, Text(row, "class", 24), level is >= 1 and <= 300 ? (int)level.Value : null,
            Text(row, "place", 128), joined, left);
    }

    static long? Whole(LuaTable row, string field) => row.TryGetField(field, out var value) && value is LuaNumber number ? number.Integer : null;

    static string? Text(LuaTable row, string field, int limit) =>
        row.TryGetField(field, out var value) && value is LuaString { Value: var text } && text.Length <= limit &&
        !string.IsNullOrWhiteSpace(text) && !text.Any(character => char.IsControl(character) || character == '|') ? text.Trim() : null;
}
