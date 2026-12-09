using ForeverAtlas.Farming.LootLog;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class LootLogFields
{
    internal static LootLogExport? Normalize(SavedVariablesFields root)
    {
        var section = root.OptionalObject("lootLog");
        if (section is null || section.OptionalInt32("version") != LootLogExport.CurrentVersion) return null;
        var windows = section.Array("windows", Window, LootLogExport.MaximumRows) ??
            throw section.Invalid("windows", "must be a table of loot windows");
        section.Ignore("first");
        section.Ignore("nextIndex");
        section.Ignore("rows");
        section.WarnAboutUnknownFields();
        var log = new LootLogExport(LootLogExport.CurrentVersion, windows);
        return log.IsValid() ? log : throw section.Invalid("windows", "must be a bounded log of unique loot windows");
    }

    static LootWindowObservation Window(SavedVariablesFields row) => new(row.Text("recordId"), row.Timestamp("observedAt"),
        row.OptionalInt32("mapId"), row.OptionalBoolean("isRateSample") ?? throw row.Invalid("isRateSample", "is required"),
        row.Array("sources", Source, LootWindowObservation.MaximumRows) ?? []);

    static LootSourceObservation Source(SavedVariablesFields row) => new(row.OptionalText("sourceType"), row.OptionalInt32("sourceId"),
        row.OptionalText("sourceName"), row.Array("items", item => new LootItemObservation(item.PositiveInt32("itemId"), item.PositiveInt32("quantity")),
            LootWindowObservation.MaximumRows) ?? throw row.Invalid("items", "must be a table"));
}
