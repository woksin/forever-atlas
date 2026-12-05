namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class OutgoingMailFields
{
    internal static ExportedOutgoingMail Read(SavedVariablesFields section, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        if (section.Int32("version") != ExportedOutgoingMail.CurrentVersion)
            throw section.Invalid("version", "is unsupported; update Forever Atlas");
        if (observedAt is not { } at)
            throw section.Invalid("observedAt", "must be Unix seconds");
        var records = section.Array("records", Record, ExportedOutgoingMail.MaximumRecords)
            ?? throw section.Invalid("records", "must be an array");
        var normalized = new ExportedOutgoingMail(ExportedOutgoingMail.CurrentVersion, completeness, at, records);
        return normalized.IsValid() ? normalized : throw section.Invalid("records", "must be a valid partial log of sent mail");
    }

    static ObservedOutgoingMail Record(SavedVariablesFields fields)
    {
        fields.Ignore("recipientKey");
        fields.Ignore("transferPending");
        return new()
        {
            RecordId = fields.Text("recordId"),
            RecipientName = fields.Text("recipientName"),
            RecipientRealm = fields.OptionalText("recipientRealm"),
            SentAt = fields.Timestamp("sentAt"),
            MoneyCopper = fields.Int32("moneyCopper"),
            CodCopper = fields.Int32("codCopper"),
            Items = fields.Array("items", item => new OutgoingMailItem(item.PositiveInt32("itemId"), item.PositiveInt32("quantity")),
                ObservedOutgoingMail.MaximumItems) ?? throw fields.Invalid("items", "must be an array")
        };
    }
}
