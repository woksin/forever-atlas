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
        row.Int32("id"), row.Int32("slots"), row.OptionalInt32("freeSlots"), row.OptionalInt32("bagItemId"), row.OptionalInt32("bagSubclass"));
}
