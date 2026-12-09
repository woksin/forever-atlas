namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class GuildBankFields
{
    internal static ExportedGuildBank Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        var version = fields.Int32("version");
        if (version != ExportedGuildBank.CurrentVersion)
            throw fields.Shape("version", "is unsupported; update Forever Atlas", "supportedVersion", "unsupportedVersion");

        var tabs = fields.Array("tabs", Tab, ExportedGuildBank.MaximumTabs);
        var reading = new ExportedGuildBank(version, completeness, at.GetValueOrDefault(), fields.Text("guildName"), tabs ?? []);
        return reading.IsValid() ? reading : throw fields.Invalid("tabs", "must be a dated list of viewed guild bank tabs");
    }

    static GuildBankTab Tab(SavedVariablesFields fields) => new(fields.PositiveInt32("tabIndex"), fields.Text("name"), fields.Timestamp("observedAt"),
        fields.Array("stacks", stack => new GuildBankStack(stack.PositiveInt32("slot"), stack.PositiveInt32("itemId"), stack.PositiveInt32("quantity")),
            GuildBankTab.MaximumSlots) ?? throw fields.Invalid("stacks", "must be a table"));
}
