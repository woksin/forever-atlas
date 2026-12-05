using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddWantedItems()
        {
            if (export.WantedItems is not { Length: > 0 } entries) return null;
            if (!ValidIdentities(entries)) return $"The wanted items section {Invalid}";

            var validator = new SetWantedItemValidator();
            var restored = 0;
            foreach (var entry in entries)
            {
                var owner = Character(entry.OwnerId);
                var set = new SetWantedItem(workspace, owner ?? new CharacterId(entry.OwnerId), entry.ItemId, entry.TargetCopper, entry.Note);
                var observed = _itemInfo.ContainsKey(ItemInfoId.For(workspace, entry.ItemId).Value);
                // A file always holds the catalog entry of an item it wants. A merge may leave the catalog out, and
                // then the entry is left out too: nothing is wanted that the workspace has not observed (ADR 0191).
                if (!validator.Validate(set).IsValid || (!observed && seed is null)) return $"A wanted item {Invalid}";
                if (!observed)
                {
                    Warn(WorkspaceImportWarnings.WantedItemNotInCatalog);
                    continue;
                }

                if (!IsActiveOwner(owner))
                {
                    Warn(WorkspaceImportWarnings.WantedItemOwnerUnavailable);
                    continue;
                }

                Events.Add(new(workspace, set.ToEvent()));
                restored++;
            }

            Sections.Add(new(WorkspaceImportSections.WantedItems, restored, entries.Length - restored));
            return null;
        }

        static bool ValidIdentities(WantedItemExport[] entries)
        {
            if (entries.Length > WantedList.MaximumItems) return false;
            var seen = new HashSet<(Guid Owner, int Item)>();
            return entries.All(entry => entry is not null && seen.Add((entry.OwnerId, entry.ItemId)));
        }

        bool IsActiveOwner(CharacterId? owner) => owner is not null && !_archived.Contains(owner) && !_linkedAliases.Contains(owner);
    }
}
