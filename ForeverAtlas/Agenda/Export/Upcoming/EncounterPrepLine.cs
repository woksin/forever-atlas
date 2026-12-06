using ForeverAtlas.Addon.Export;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Export.Upcoming;

internal static class EncounterPrepLine
{
    const int MaximumLength = 120;

    internal static async Task<(string? Line, string? Refusal)> Select(IReadModels models, WorkspaceId workspace, string build, string? id)
    {
        if (id is null) return (null, null);
        if (id.Length != 64 || !id.All(character => character is >= '0' and <= '9' or >= 'a' and <= 'f'))
            return (null, "Choose a saved encounter prep note.");

        var book = await models.GetInstanceById<EncounterPrepBook>(workspace.Value);
        var note = book?.Entries.FirstOrDefault(entry => entry.Key.Id() == id);
        if (note is null || !string.Equals(note.Key.Build, build, StringComparison.OrdinalIgnoreCase))
            return (null, "Choose an encounter note for the selected character's imported game build.");

        var excerpt = CleanLine(note.Text);
        if (excerpt.Length == 0) return (null, "The note does not contain text the addon can display.");
        var instance = Shorten(CleanLine(note.Key.Instance), 24);
        var boss = Shorten(CleanLine(note.Key.Boss), 24);
        var prefix = string.Join(" / ", new[] { instance, boss }.Where(part => part.Length > 0));
        var label = prefix.Length == 0 ? excerpt : $"{prefix}: {excerpt}";
        return (Shorten(label, MaximumLength), null);
    }

    static string CleanLine(string value) => AddonExportScope.Clean(string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));

    static string Shorten(string value, int maximum) => value.Length <= maximum ? value : $"{value[..(maximum - 1)].TrimEnd()}…";
}
