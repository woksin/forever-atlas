using ForeverAtlas.Characters.Preparation;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class BuffFields
{
    internal static ExportedActiveBuffs Active(SavedVariablesFields section, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        RequireVersion(section, ExportedActiveBuffs.CurrentVersion);
        var buffs = section.Array("buffs", row => new ActiveBuff(row.PositiveInt32("spellId"), row.Text("name"),
            row.OptionalInt32("remainingSeconds")), ExportedActiveBuffs.MaximumBuffs);
        var snapshot = new ExportedActiveBuffs(ExportedActiveBuffs.CurrentVersion, completeness, observedAt ?? default, buffs ?? []);
        return snapshot.IsValid() && buffs is not null ? snapshot : throw section.Invalid("buffs", "must be a dated active-buff snapshot");
    }

    internal static ExportedPersonalWorldBuffs World(SavedVariablesFields section, SectionCompleteness completeness, DateTimeOffset? observedAt)
    {
        RequireVersion(section, ExportedPersonalWorldBuffs.CurrentVersion);
        var supported = section.OptionalBoolean("supported") ?? throw section.Invalid("supported", "must be a boolean");
        var rows = section.Array("rows", row => new WorldBuffGain(row.Text("id"), row.PositiveInt32("spellId"), row.Text("name"),
            row.Timestamp("at"), row.OptionalText("zone")), ExportedPersonalWorldBuffs.MaximumRows);
        var log = new ExportedPersonalWorldBuffs(ExportedPersonalWorldBuffs.CurrentVersion, completeness, observedAt ?? default, supported, rows ?? []);
        return log.IsValid() && rows is not null ? log : throw section.Invalid("rows", "must be a dated personal world-buff log");
    }

    static void RequireVersion(SavedVariablesFields section, int version)
    {
        if (section.Int32("version") != version)
            throw section.Shape("version", "is unsupported; update Forever Atlas", "supportedVersion", "unsupportedVersion");
    }
}
