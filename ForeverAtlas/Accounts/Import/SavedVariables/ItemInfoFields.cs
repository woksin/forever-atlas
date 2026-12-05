using ForeverAtlas.Inventory.ItemCatalog;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class ItemInfoFields
{
    internal static ItemInfoObservation[]? Normalize(SavedVariablesFields root)
    {
        var section = root.OptionalObject("items");
        if (section is null)
        {
            return null;
        }

        var version = section.OptionalInt32("version");
        if (version is not (2 or 3))
        {
            return null;
        }

        var items = section.IndexedRows("byId", (id, fields) => Observation(id, fields, version == 3), ItemInfoObservation.MaximumRows) ??
            throw section.Invalid("byId", "must be a table keyed by item ID");
        if (version == 3 && section.OptionalInt32("suffixStatsSkipped") is < 0)
        {
            throw section.Invalid("suffixStatsSkipped", "must be nonnegative");
        }
        section.WarnAboutUnknownFields();
        return items;
    }

    static ItemInfoObservation Observation(long itemId, SavedVariablesFields fields, bool hasStatsFields)
    {
        if (itemId > int.MaxValue)
        {
            throw fields.Invalid("itemId", "is outside the supported integer range");
        }

        var stats = hasStatsFields ? fields.NamedNumbers("stats", ObservedItemStat.MaximumCount, ObservedItemStat.MaximumValue) : null;
        var item = new ItemInfoObservation((int)itemId, fields.Timestamp("observedAt"), fields.Text("name"),
            fields.OptionalInt32("quality"), fields.OptionalInt32("itemLevel"), fields.OptionalInt32("requiredLevel"),
            fields.OptionalInt32("classId"), fields.OptionalInt32("subclassId"), fields.OptionalText("equipSlot"),
            fields.OptionalInt32("stackSize"), fields.OptionalInteger("vendorSellCopper"), fields.OptionalText("icon"),
            stats is { Length: > 0 } ? stats.Select(entry => new ObservedItemStat(entry.Key, entry.Value)).ToArray() : null,
            hasStatsFields ? fields.OptionalInt32("armor") : null);
        return item.IsValid() ? item : throw fields.Invalid("observation", "must contain valid item information");
    }
}
