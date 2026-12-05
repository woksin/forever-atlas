namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class DeathFields
{
    internal static ExportedDeaths Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        if (fields.Int32("version") != ExportedDeaths.CurrentVersion)
            throw fields.Shape("version", "is unsupported; update Forever Atlas", "supportedVersion", "unsupportedVersion");

        var records = fields.Array("records", ReadDeath, ExportedDeaths.MaximumEntries) ?? [];
        var export = new ExportedDeaths(ExportedDeaths.CurrentVersion, completeness, at ?? default, records);
        return export.IsValid() ? export : throw fields.Invalid("records", "must be a valid dated partial death log");
    }

    static ObservedDeath ReadDeath(SavedVariablesFields fields) => new(fields.Text("recordId"), fields.Timestamp("at"),
        fields.OptionalInt32("level"), fields.OptionalText("zone"), fields.OptionalText("cause"));
}
