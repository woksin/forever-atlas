using ForeverAtlas.Progression.Instances.Recaps;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class InstanceRecapFields
{
    internal static ExportedInstanceRecaps? Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        if (completeness != SectionCompleteness.Partial || fields.OptionalInt32("version") != 1 || at is null) return null;
        var normalized = new ExportedInstanceRecaps(1, at.Value, fields.Array("rows", ReadRow, ExportedInstanceRecaps.MaximumRows) ?? []);
        return normalized.IsValid() ? normalized : throw fields.Invalid("rows", "invalid instance recap observation");
    }

    static InstanceRecap ReadRow(SavedVariablesFields row) => new(row.Text("id"), row.OptionalText("name"), row.Timestamp("enteredAt"),
        row.OptionalTimestamp("exitedAt"), row.OptionalInteger("goldCopper"),
        row.Array("loot", item => new RunLootReceipt(item.Int32("itemId"), item.Int32("quantity")), ExportedInstanceRecaps.MaximumLoot) ?? [],
        row.Array("encounters", item => new RunEncounterObservation(item.Int32("encounterId"), item.Text("name"), item.Text("phase"), item.Timestamp("at")),
            ExportedInstanceRecaps.MaximumEncounters) ?? []);
}
