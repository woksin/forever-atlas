using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Progression.Gear.Targets.Setting;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddGearTargets()
        {
            if (export.GearTargets is not { Length: > 0 } entries) return null;
            if (!ValidGearTargets(entries)) return $"The gear targets section {Invalid}";

            var restored = 0;
            foreach (var entry in entries)
            {
                var character = Entered(entry.CharacterId);
                if (character is null || !IsActiveOwner(character))
                {
                    Warn(WorkspaceImportWarnings.GearTargetCharacterUnavailable);
                    continue;
                }

                Events.Add(new(workspace, new GearTargetSet(character, entry.Slot, entry.ItemId)));
                restored++;
            }
            Sections.Add(new(WorkspaceImportSections.GearTargets, restored, entries.Length - restored));
            return null;
        }

        static bool ValidGearTargets(GearTargetExport[] entries)
        {
            if (entries.Length > GearTargetList.MaximumTargets) return false;
            var seen = new HashSet<GearTargetExport>();
            return entries.All(entry => entry is { ItemId: > 0 } && entry.CharacterId != Guid.Empty &&
                GearTarget.IsEquipmentSlot(entry.Slot) && seen.Add(entry));
        }
    }
}
