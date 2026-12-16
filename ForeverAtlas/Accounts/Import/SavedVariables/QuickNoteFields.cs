using ForeverAtlas.Characters.Journal.InGame;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class QuickNoteFields
{
    internal static ExportedQuickNote[] Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (fields.Int32("version") != 1 || completeness != SectionCompleteness.Partial || observedAt is null)
            throw fields.Invalid("version", "must identify a supported partial log of in-game notes");
        var notes = fields.Array("notes", Note, ExportedQuickNote.MaximumNotes) ?? throw fields.Invalid("notes", "must be an array");
        return notes.All(note => note.NotedAt <= observedAt.Value) ? notes : throw fields.Invalid("notes", "contain a note after the observation");
    }

    static ExportedQuickNote Note(SavedVariablesFields fields)
    {
        var text = Clean(fields, "text", ExportedQuickNote.MaximumTextLength);
        var zone = Clean(fields, "zone", QuickNoteZone.MaximumLength);
        var at = fields.Timestamp("notedAt");
        if (text.Length == 0) throw fields.Invalid("text", "must contain note text");
        if (at.ToUnixTimeSeconds() <= 0) throw fields.Invalid("notedAt", "must be a positive game time");
        return new(new(text), at, zone.Length == 0 ? null : new(zone));
    }

    static string Clean(SavedVariablesFields fields, string field, int maximum)
    {
        var text = fields.OptionalText(field) ?? string.Empty;
        if (text.Length > maximum) throw fields.Invalid(field, $"must contain no more than {maximum} characters");
        return string.Concat(text.Where(value => !char.IsControl(value))).Trim();
    }
}
