using ForeverAtlas.Progression.Quests.RewardChoices;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

static class QuestRewardOfferFields
{
    internal static ExportedQuestRewardOffers? Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        if (completeness != SectionCompleteness.Partial || fields.OptionalInt32("version") != 1 || at is null) return null;
        var rows = fields.Array("rows", ReadOffer, ExportedQuestRewardOffers.MaximumRows);
        var normalized = new ExportedQuestRewardOffers(1, at.Value, rows ?? throw fields.Invalid("rows", "missing reward offers"));
        return normalized.IsValid() ? normalized : throw fields.Invalid("rows", "invalid reward offers");
    }

    static QuestRewardOffer ReadOffer(SavedVariablesFields row) => new(row.Text("id"), row.Int32("questId"), row.Text("questTitle"),
        row.Timestamp("at"), row.Array("choices", choice => new QuestRewardChoice(choice.Int32("index"), choice.OptionalInt32("itemId"),
            choice.OptionalInt32("quantity"), choice.OptionalInteger("vendorUnitCopper"), choice.OptionalInt32("bindType")), QuestRewardOffer.MaximumChoices)
            ?? throw row.Invalid("choices", "missing reward choices"));
}
