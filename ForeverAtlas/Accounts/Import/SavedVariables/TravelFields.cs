namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class TravelFields
{
    static bool Supported(SavedVariablesFields fields, SectionCompleteness completeness) =>
        fields.OptionalInt32("version") == 1 && completeness != SectionCompleteness.Unknown;

    internal static ExportedFlightMap[]? FlightMaps(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (!Supported(fields, completeness)) return null;

        var maps = fields.Array("maps", FlightMap, ExportedFlightMap.MaximumZones);
        return ExportedFlightMap.ValidCollection(maps) ? maps : throw fields.Invalid("maps", "must contain one valid reading per zone");
    }

    static ExportedFlightMap FlightMap(SavedVariablesFields row) => new(row.Text("zone"), row.Timestamp("observedAt"),
        row.Array("nodes", node => node.Text("name"), ExportedFlightMap.MaximumNodes) ?? throw row.Invalid("nodes", "must contain node readings"));

    internal static ExportedHearth? Hearth(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (!Supported(fields, completeness) || observedAt is not { } at) return null;

        var reading = new ExportedHearth(at, fields.OptionalText("bindLocation"), fields.OptionalInt32("remainingSeconds"));
        return reading.IsValid() ? reading : throw fields.Invalid("hearth", "must contain a valid bind location or cooldown reading");
    }
}
