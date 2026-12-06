using ForeverAtlas.Accounts.Import.LootAddons;
using ForeverAtlas.Accounts.Import.LootAddons.Reading;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>Own-character evidence for a private backup; no source identifiers, names, links or raw text.</summary>
public sealed record LootAddonExport(Guid CharacterId, LootAddonEntry[] Entries)
{
    internal static bool Valid(LootAddonExport[] rows) => rows.All(row => row is { CharacterId: var id, Entries: { Length: > 0 } entries } &&
        id != Guid.Empty && entries.Length <= CharacterLootAddonHistory.MaxEntries && entries.All(entry => entry is not null && entry.IsValid()) &&
        entries.Count(entry => entry.IsSoftReserve) <= CharacterLootAddonHistory.MaxReserves &&
        entries.Count(entry => !entry.IsSoftReserve) <= CharacterLootAddonHistory.MaxAwards &&
        entries.DistinctBy(entry => entry.RecordId, StringComparer.OrdinalIgnoreCase).Count() == entries.Length) &&
        rows.DistinctBy(row => row.CharacterId).Count() == rows.Length;
}
