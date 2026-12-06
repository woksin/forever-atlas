using ForeverAtlas.Progression.Gear.ItemSets.Observing;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

internal static class ItemSetProgressFields
{
    internal static ExportedItemSetProgress Read(SavedVariablesFields fields, SectionCompleteness completeness, DateTimeOffset? at)
    {
        var snapshot = new ExportedItemSetProgress(fields.Int32("version"), completeness, at ?? default,
            fields.Array("sets", Set, ExportedItemSetProgress.MaximumSets) ?? []);
        return snapshot.IsValid() ? snapshot : throw fields.Invalid("sets", "must contain a dated partial item set observation");
    }

    static ObservedItemSet Set(SavedVariablesFields fields) => new(
        fields.Text("name"), fields.Int32("equipped"), fields.Int32("total"), fields.Timestamp("observedAt"),
        fields.Array("members", Text, ObservedItemSet.MaximumMembers) ?? [],
        fields.Array("bonuses", Text, ObservedItemSet.MaximumBonuses) ?? [],
        fields.Array("pieces", Piece, ObservedItemSet.MaximumMembers) ?? []);

    static string Text(SavedVariablesFields fields) => fields.Text("text");

    static ObservedItemSetPiece Piece(SavedVariablesFields fields) =>
        new(fields.PositiveInt32("itemId"), fields.Text("name"), fields.OptionalInt32("equippedSlot"), fields.OptionalText("equipType"));
}
