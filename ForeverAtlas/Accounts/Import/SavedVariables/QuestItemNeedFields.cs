using ForeverAtlas.Progression.Quests.ItemNeeds;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class QuestItemNeedFields
{
    internal static ExportedQuestItemNeeds? Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        if (completeness != SectionCompleteness.Partial || fields.OptionalInt32("version") != 1 || at is null) return null;
        var rows = fields.Array("rows", row => new QuestItemObjective(row.Int32("questId"), row.Text("questTitle"), row.Int32("objective"),
            row.Text("text"), row.OptionalInt32("itemId"), row.OptionalInt32("have"), row.OptionalInt32("need"), row.OptionalBoolean("finished")),
            ExportedQuestItemNeeds.MaximumRows);
        var normalized = new ExportedQuestItemNeeds(1, at.Value, rows ?? throw fields.Invalid("rows", "missing quest objectives"));
        return normalized.IsValid() ? normalized : throw fields.Invalid("rows", "invalid quest objectives");
    }
}
