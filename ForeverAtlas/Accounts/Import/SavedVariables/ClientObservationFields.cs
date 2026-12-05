using ForeverAtlas.Accounts.Import.ClientObservations;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class ClientObservationFields
{
    internal static ExportedEventCalendar? Calendar(SavedVariablesFields? fields)
    {
        if (fields is null) return null;
        var version = fields.Int32("version");
        var rows = fields.Array("rows", row => new CalendarSighting(row.Text("kind"), row.Text("title"),
            row.Timestamp("observedAt"), row.Timestamp("reportedEndAt")), ExportedEventCalendar.MaximumRows);
        fields.WarnAboutUnknownFields();
        var section = new ExportedEventCalendar(version, rows ?? []);
        if (!section.IsValid()) throw fields.Invalid("rows", "must contain valid dated calendar sightings");
        return section.Rows.Length > 0 ? section : null;
    }

    internal static ExportedApiCapabilities? Capabilities(SavedVariablesFields? fields)
    {
        if (fields is null) return null;
        var version = fields.Int32("version");
        var rows = fields.Array("rows", row => new ApiCapabilityInterval(row.Text("group"), row.Text("state"),
            row.Timestamp("firstSeenAt"), row.Timestamp("lastSeenAt")), ExportedApiCapabilities.MaximumRows);
        fields.WarnAboutUnknownFields();
        var section = new ExportedApiCapabilities(version, rows ?? []);
        if (!section.IsValid()) throw fields.Invalid("rows", "must contain valid API capability intervals");
        return section.Rows.Length > 0 ? section : null;
    }
}
