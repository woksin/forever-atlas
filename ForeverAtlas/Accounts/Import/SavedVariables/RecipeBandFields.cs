namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class RecipeBandFields
{
    internal static ExportedRecipeBands? Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? _)
    {
        if (fields.Int32("version") != ExportedRecipeBands.CurrentVersion || completeness == SectionCompleteness.Unknown) return null;

        var scans = fields.Array("scans", Scan, ExportedRecipes.MaximumBooks) ?? [];
        var section = new ExportedRecipeBands(ExportedRecipeBands.CurrentVersion, completeness, scans);
        return section.IsValid() ? section : throw fields.Invalid("scans", "must contain valid dated partial recipe difficulty observations");
    }

    static RecipeBandScan Scan(SavedVariablesFields fields) => new(
        fields.Text("professionKey"), fields.Int32("skill"), fields.Timestamp("observedAt"), fields.OptionalText("build"),
        fields.Array("readings", row => new RecipeBandReading(row.OptionalInt32("recipeId"), row.OptionalText("name"), row.Text("color")),
            ExportedRecipes.MaximumRecipes) ?? []);
}
