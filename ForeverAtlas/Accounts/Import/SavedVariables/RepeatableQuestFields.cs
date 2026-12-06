using ForeverAtlas.Agenda.Repeatables.Observing;
using ForeverAtlas.Agenda.Resets;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class RepeatableQuestFields
{
    internal static ExportedRepeatableQuests? Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        if (completeness != SectionCompleteness.Partial || fields.OptionalInt32("version") != ExportedRepeatableQuests.CurrentVersion || at is null)
            return null;
        var rows = fields.Array("rows", ReadQuest, ExportedRepeatableQuests.MaximumRows);
        var normalized = new ExportedRepeatableQuests(ExportedRepeatableQuests.CurrentVersion, at.Value,
            rows ?? throw fields.Invalid("rows", "missing repeatable quest observations"), fields.OptionalTimestamp("dailyResetAt"));
        return normalized.IsValid() ? normalized : throw fields.Invalid("rows", "invalid repeatable quest observations");
    }

    static RepeatableQuestReading ReadQuest(SavedVariablesFields row)
    {
        var cadence = row.Text("cadence") switch
        {
            "daily" => ResetCadence.Daily,
            "weekly" => ResetCadence.Weekly,
            _ => throw row.Invalid("cadence", "must be daily or weekly")
        };
        return new(row.Int32("questId"), row.OptionalText("name"), cadence, row.OptionalBoolean("cadenceAssumed") == true,
            row.OptionalBoolean("assumeResetFlag") == true, row.OptionalBoolean("seenInLog") == true, row.OptionalBoolean("completionFlag"),
            row.OptionalTimestamp("turnedInAt"), row.OptionalInt32("rewardCopper") is { } copper ? new Copper(copper) : null,
            row.OptionalInt32("reputation"));
    }
}
