using ForeverAtlas.Accounts.Import.LootAddons.Reading;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddLootAddonHistory()
        {
            if (seed is not null || export.LootAddonHistory is not { Length: > 0 } rows) return null;
            if (!LootAddonExport.Valid(rows)) return $"The loot addon history section {Invalid}";

            var owners = new HashSet<CharacterId>();
            foreach (var row in rows)
            {
                if (Character(row.CharacterId) is not { } owner || !owners.Add(owner))
                    return $"A loot addon history character {Invalid}";

                Events.Add(new(owner, new CharacterLootAddonEvidenceRecorded(workspace, row.Entries)));
                if (TooManyEvents() is { } tooMany) return tooMany;
            }
            Sections.Add(new(WorkspaceImportSections.LootAddonHistory, rows.Length, 0));
            return null;
        }
    }
}
