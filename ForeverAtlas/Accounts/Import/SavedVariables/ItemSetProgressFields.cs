using ForeverAtlas.Progression.Gear.ItemSets.Observing;

namespace ForeverAtlas.Accounts.Import.SavedVariables;

internal static class ItemSetProgressFields
{
    const long MaximumUnixSeconds = 253402300799;

    internal static ExportedItemSetProgress? Read(SavedVariablesFields sections)
    {
        if (sections.TableOrNull("itemSetProgress") is not { } fields) return null;
        if (OptionalInt32(fields.Take("version")) != ExportedItemSetProgress.CurrentVersion) return null;
        if (fields.Take("completeness") is not LuaString { Value: "partial" }) return null;
        if (OptionalTimestamp(fields) is not { } at) return null;

        var sets = fields.BoundedRows("sets", row => Set(row, at), ExportedItemSetProgress.MaximumSets)
            .DistinctBy(set => (set.Name, set.Total)).ToArray();
        fields.WarnAboutUnknownFields();
        return sets.Length == 0 ? null : new(ExportedItemSetProgress.CurrentVersion, SectionCompleteness.Partial, at, sets);
    }

    static ObservedItemSet? Set(SavedVariablesFields fields, DateTimeOffset sectionAt)
    {
        if (OptionalText(fields.Take("name"), 128) is not { } name) return null;
        if (OptionalInt32(fields.Take("equipped")) is not { } equipped) return null;
        if (OptionalInt32(fields.Take("total")) is not { } total) return null;
        if (OptionalTimestamp(fields) is not { } observedAt) return null;

        var members = fields.BoundedRows("members", row => OptionalText(row.Take("text"), 128), ObservedItemSet.MaximumMembers);
        var bonuses = fields.BoundedRows("bonuses", row => OptionalText(row.Take("text"), 512), ObservedItemSet.MaximumBonuses);
        var pieces = fields.BoundedRows("pieces", Piece, ObservedItemSet.MaximumMembers)
            .Where(piece => members.Contains(piece.Name)).DistinctBy(piece => piece.ItemId).ToArray();
        var set = new ObservedItemSet(name, equipped, total, observedAt, members, bonuses, pieces);
        return set.IsValid(sectionAt) ? set : null;
    }

    static ObservedItemSetPiece? Piece(SavedVariablesFields fields)
    {
        var itemId = OptionalInt32(fields.Take("itemId"));
        var name = OptionalText(fields.Take("name"), 128);
        var rawSlot = fields.Take("equippedSlot");
        var rawEquipType = fields.Take("equipType");
        var slot = OptionalInt32(rawSlot);
        var equipType = OptionalText(rawEquipType, 64);
        if (itemId is null || name is null) return null;
        if (slot is null && rawSlot is not LuaNil) return null;
        if (equipType is null && rawEquipType is not LuaNil) return null;

        var piece = new ObservedItemSetPiece(itemId.Value, name, slot, equipType);
        return piece.IsValid() ? piece : null;
    }

    static string? OptionalText(LuaValue field, int maximum) =>
        field is LuaString { Value: var value } && ObservedItemSet.IsPlain(value, maximum) ? value : null;

    static int? OptionalInt32(LuaValue field) =>
        field is LuaNumber { Integer: >= int.MinValue and <= int.MaxValue and var value } ? (int)value : null;

    static DateTimeOffset? OptionalTimestamp(SavedVariablesFields fields) =>
        fields.Take("observedAt") is LuaNumber { Integer: > 0 and <= MaximumUnixSeconds and var seconds }
            ? DateTimeOffset.FromUnixTimeSeconds(seconds)
            : null;
}
