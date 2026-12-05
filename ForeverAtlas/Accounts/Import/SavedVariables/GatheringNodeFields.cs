using ForeverAtlas.Farming.Gathering.Observing;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class GatheringNodeFields
{
    internal static ExportedGatheringNodes? Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        if (completeness != SectionCompleteness.Partial || fields.OptionalInt32("version") != 1 || at is null) return null;
        var rows = fields.Array("rows", ReadNode, ExportedGatheringNodes.MaximumRows);
        var normalized = new ExportedGatheringNodes(1, at.Value, rows ?? throw fields.Invalid("rows", "missing gathering receipts"));
        return normalized.IsValid() ? normalized : throw fields.Invalid("rows", "invalid gathering receipts");
    }

    static GatheringNodeReceipt ReadNode(SavedVariablesFields row) => new(row.Text("id"), row.Text("kind"), row.OptionalText("nodeName"),
        row.Text("zone"), row.OptionalInt32("mapId"), row.OptionalInt32("x"), row.OptionalInt32("y"), row.Timestamp("at"),
        row.Array("items", item => new GatheringItem(item.Int32("itemId"), item.Int32("quantity")), GatheringNodeReceipt.MaximumItems)
            ?? throw row.Invalid("items", "missing gathering yields"));
}
