using ForeverAtlas.Inventory.ItemCatalog;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class ItemInfoFields
{
    internal static ItemInfoObservation[]? Normalize(SavedVariablesFields root)
    {
        var section = root.OptionalObject("items");
        if (section is null || section.OptionalInt32("version") != 2)
        {
            return null;
        }

        var items = section.IndexedRows("byId", Observation, ItemInfoObservation.MaximumRows) ??
            throw section.Invalid("byId", "must be a table keyed by item ID");
        section.WarnAboutUnknownFields();
        return items;
    }

    static ItemInfoObservation Observation(long itemId, SavedVariablesFields fields)
    {
        if (itemId > int.MaxValue)
        {
            throw fields.Invalid("itemId", "is outside the supported integer range");
        }

        var item = new ItemInfoObservation((int)itemId, fields.Timestamp("observedAt"), fields.Text("name"),
            fields.OptionalInt32("quality"), fields.OptionalInt32("itemLevel"), fields.OptionalInt32("requiredLevel"),
            fields.OptionalInt32("classId"), fields.OptionalInt32("subclassId"), fields.OptionalText("equipSlot"),
            fields.OptionalInt32("stackSize"), fields.OptionalInteger("vendorSellCopper"), fields.OptionalText("icon"));
        return item.IsValid() ? item : throw fields.Invalid("observation", "must contain valid item information");
    }
}
