using ForeverAtlas.Workshop.Enchanting.Yields;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class DisenchantYieldFields
{
    internal static ExportedDisenchantYields? Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        if (completeness != SectionCompleteness.Partial || fields.OptionalInt32("version") != 1 || at is null) return null;
        var normalized = new ExportedDisenchantYields(1, at.Value,
            fields.Array("rows", ReadRow, ExportedDisenchantYields.MaximumRows) ?? []);
        return normalized.IsValid() ? normalized : throw fields.Invalid("rows", "invalid disenchant yield observation");
    }

    static DisenchantReceipt ReadRow(SavedVariablesFields row) => new(row.Text("id"), row.Int32("itemId"), row.Timestamp("at"),
        row.Array("materials", material => new DisenchantMaterial(material.Int32("itemId"), material.Int32("quantity")),
            ExportedDisenchantYields.MaximumMaterials) ?? []);
}
