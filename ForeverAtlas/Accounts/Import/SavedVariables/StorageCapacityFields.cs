namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class StorageCapacityFields
{
    internal static StorageCapacityObservation? Read(SavedVariablesFields fields)
    {
        if (fields.OptionalObject("capacity") is not { } capacity) return null;
        var complete = capacity.OptionalBoolean("complete") ?? throw capacity.Invalid("complete", "must be a boolean");
        var rows = capacity.Array("containers", Container, StorageCapacityObservation.MaximumContainers) ?? [];
        capacity.WarnAboutUnknownFields();
        return new(complete, rows);
    }

    static StorageContainerSlots Container(SavedVariablesFields row) => new(
        Id: row.Int32("id"), Slots: row.Int32("slots"), FreeSlots: row.OptionalInt32("freeSlots"),
        BagItemId: row.OptionalInt32("bagItemId"), BagSubclass: row.OptionalInt32("bagSubclass"), BagFamily: BagFamily(row));

    static uint? BagFamily(SavedVariablesFields row) => row.OptionalInteger("bagFamily") switch
    {
        null => null,
        >= 0 and <= uint.MaxValue and var family => (uint)family,
        _ => throw row.Invalid("bagFamily", "must be an unsigned 32-bit mask")
    };
}
