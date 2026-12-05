using ForeverAtlas.Ledger.OwnTransfers;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class OwnMailTransferFields
{
    internal static ExportedOwnMailTransfer[] Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (fields.Int32("version") != 1 || completeness != SectionCompleteness.Partial || observedAt is null)
            throw fields.Invalid("version", "must be a supported partial log of completed own mail transfers");
        var rows = fields.Array("records", Record, OwnMailReceipt.MaximumRecords) ?? throw fields.Invalid("records", "must be an array");
        return rows.All(row => row.Receipt.CompletedAt <= observedAt.Value) ? rows : throw fields.Invalid("records", "contain a pickup after the observation");
    }

    static ExportedOwnMailTransfer Record(SavedVariablesFields fields)
    {
        var sender = ForeverAtlasSavedVariablesNormalizer.SourceKeyFor(fields.Text("senderKey"));
        var receipt = new OwnMailReceipt(fields.Text("recordId"), fields.Timestamp("sentAt"), fields.Timestamp("completedAt"), fields.Integer("moneyCopper"),
            fields.Array("items", item => new OwnMailItem(item.PositiveInt32("itemId"), item.PositiveInt32("quantity")), OwnMailReceipt.MaximumItems)
                ?? throw fields.Invalid("items", "must be an array"));
        return receipt.IsValid() ? new(sender, receipt) : throw fields.Invalid("recordId", "must identify a valid completed own mail transfer");
    }
}
