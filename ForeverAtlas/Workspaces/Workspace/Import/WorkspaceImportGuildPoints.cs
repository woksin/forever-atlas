using ForeverAtlas.Agenda.GuildPoints.Recording;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        string? AddGuildPoints()
        {
            if (export.GuildPoints is not { Length: > 0 } entries) return null;
            if (!GuildPointExport.Valid(entries)) return $"The guild points section {Invalid}";

            var restored = 0;
            foreach (var entry in entries)
            {
                var owner = Entered(entry.Balance.OwnerId.Value);
                if (owner is null || IsRetiredHere(owner) || IsLinkedAway(entry.Balance.OwnerId.Value))
                {
                    Warn(WorkspaceImportWarnings.GuildPointsCharacterUnavailable);
                    continue;
                }

                var balance = entry.Balance.Normalized() with { OwnerId = owner };
                Events.Add(new(workspace, new GuildPointsRecorded(Balance: balance, TypedAt: entry.TypedAt.ToUniversalTime())));
                restored++;
            }

            Sections.Add(new(WorkspaceImportSections.GuildPoints, restored, entries.Length - restored));
            return null;
        }
    }
}
