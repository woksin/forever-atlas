namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class ExperienceFields
{
    internal static ExportedXpGains Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        if (fields.Int32("version") != ExportedXpGains.CurrentVersion)
            throw fields.Shape("version", "is unsupported; update Forever Atlas", "supportedVersion", "unsupportedVersion");

        var spans = fields.Array("spans", Span, ExportedXpGains.MaximumSpans) ?? [];
        var export = new ExportedXpGains(ExportedXpGains.CurrentVersion, completeness, at ?? default, spans);
        return export.IsValid() ? export : throw fields.Invalid("spans", "must be a valid dated partial XP log");
    }

    static ObservedXpSpan Span(SavedVariablesFields fields) => new(fields.Text("recordId"), fields.Timestamp("startedAt"),
        fields.OptionalTimestamp("endedAt"), fields.Array("gains", Gain, ExportedXpGains.MaximumGainsPerSpan) ?? []);

    static ObservedXpGain Gain(SavedVariablesFields fields) => new(fields.Timestamp("at"), fields.PositiveInt32("xp"),
        fields.Text("cause") switch
        {
            "kill" => XpGainCause.Kill,
            "quest" => XpGainCause.Quest,
            "exploration" => XpGainCause.Exploration,
            "other" => XpGainCause.Other,
            _ => throw fields.Invalid("cause", "must be kill, quest, exploration or other")
        }, fields.OptionalInt32("restedXp"));
}
