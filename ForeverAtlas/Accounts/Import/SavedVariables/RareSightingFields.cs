using ForeverAtlas.Progression.Sightings.Observing;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class RareSightingFields
{
    internal static ExportedRareSightings? Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        if (completeness != SectionCompleteness.Partial || fields.OptionalInt32("version") != 1 || at is null) return null;
        var rows = fields.Array("rows", row => new RareSighting(row.Text("name"), row.Text("classification"), row.Text("zone"), row.Timestamp("at")),
            ExportedRareSightings.MaximumRows) ?? [];
        var normalized = new ExportedRareSightings(1, at.Value, rows);
        return normalized.IsValid() ? normalized : throw fields.Invalid("rows", "invalid sighting observation");
    }
}
