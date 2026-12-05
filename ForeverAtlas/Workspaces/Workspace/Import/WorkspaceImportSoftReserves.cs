using ForeverAtlas.Agenda.SoftReserves;
using ForeverAtlas.Agenda.SoftReserves.Setting;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddSoftReserves()
        {
            if (export.SoftReserves is not { Length: > 0 } entries) return null;
            if (!SoftReserveExport.Valid(entries)) return $"The soft reserves section {Invalid}";

            var seen = new HashSet<SoftReserveKey>();
            var restored = 0;
            foreach (var entry in entries)
            {
                var owner = Entered(entry.Details.Key.OwnerId.Value);
                if (owner is null || IsRetiredHere(owner) || IsLinkedAway(entry.Details.Key.OwnerId.Value)) continue;
                if (entry.Details.Key.ItemId is { } itemId && !_itemInfo.ContainsKey(ItemInfoId.For(workspace, itemId).Value))
                {
                    if (seed is null) return $"A soft reserve item {Invalid}";
                    continue;
                }
                var details = entry.Details.Normalized();
                details = details with { Key = details.Key with { OwnerId = owner } };
                if (!seen.Add(details.Key.Identity())) return $"The soft reserves section {Invalid}";
                Events.Add(new(workspace, new SoftReserveSet(details, entry.NotedAt)));
                restored++;
            }

            Sections.Add(new(WorkspaceImportSections.SoftReserves, restored, entries.Length - restored));
            return null;
        }
    }
}
