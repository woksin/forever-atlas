using ForeverAtlas.Progression.Quests.Watching;
using ForeverAtlas.Progression.Training.Visits;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

internal static class TrainerAndQuestFields
{
    internal static ExportedTrainerVisits TrainerVisits(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        var visits = new ExportedTrainerVisits(fields.Int32("version"), completeness, at ?? default,
            fields.Array("visits", Visit, ExportedTrainerVisits.MaximumVisits) ?? []);
        return visits.IsValid() ? visits : throw fields.Invalid("visits", "must contain bounded, dated partial trainer visits");
    }

    static TrainerVisit Visit(SavedVariablesFields fields) => new(fields.Text("trainer"), fields.Timestamp("at"), fields.OptionalInt32("listedServices"),
        fields.Array("services", Service, ExportedTrainerVisits.MaximumServices) ?? []);

    static TrainerService Service(SavedVariablesFields fields) => new(fields.Text("name"), fields.OptionalText("rank"),
        fields.OptionalText("state"), fields.OptionalInt32("requiredLevel"), fields.OptionalInteger("costCopper"));

    internal static ExportedWatchedQuests? QuestList(SavedVariablesFields? fields)
    {
        if (fields is null) return null;
        var watches = fields.Array("rows", Watch, ExportedWatchedQuests.MaximumWatches) ??
            throw fields.Invalid("rows", "must be a table, empty if no quests are watched");
        var list = new ExportedWatchedQuests(fields.Int32("version"), SectionCompleteness.Partial, fields.Timestamp("configuredAt"),
            fields.Int32("revision"), watches, []);
        fields.WarnAboutUnknownFields();
        return list.IsValid() ? list : throw fields.Invalid("rows", "must contain distinct watched ids with labels");
    }

    static QuestWatch Watch(SavedVariablesFields fields) => new(fields.PositiveInt32("questId"), fields.Text("label"), fields.OptionalText("group"));

    internal static WatchedQuestReading[] QuestReadings(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        if (fields.Int32("version") != ExportedWatchedQuests.CurrentVersion || completeness != SectionCompleteness.Partial || at is null || at <= DateTimeOffset.UnixEpoch)
            throw fields.Invalid("rows", "must be a dated partial version 1 reading");

        var rows = fields.Array("rows", Reading, ExportedWatchedQuests.MaximumWatches) ?? [];
        if (rows.Any(row => !row.IsValid() || row.At > at) || rows.Select(row => row.QuestId).Distinct().Count() != rows.Length)
            throw fields.Invalid("rows", "must contain distinct dated quest readings");
        return rows;
    }

    static WatchedQuestReading Reading(SavedVariablesFields fields) => new(fields.PositiveInt32("questId"), fields.Timestamp("at"),
        fields.OptionalText("name"), fields.OptionalBoolean("inLog"), fields.OptionalBoolean("ready"), fields.OptionalBoolean("turnedIn"));
}
