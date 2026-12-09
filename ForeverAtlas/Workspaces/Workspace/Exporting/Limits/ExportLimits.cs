using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Types;
using ForeverAtlas.Accounts.Import.Stress;
using ForeverAtlas.Exporting;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces.Workspace.Backup;
using Microsoft.Extensions.Options;
using JsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace ForeverAtlas.Workspaces.Workspace.Exporting.Limits;

/// <summary>The sections that hold more than a workspace import accepts.</summary>
[ReadModel]
[LocalOperation(LocalAccess.PrivateRead)]
public record ExportLimits(IEnumerable<ExportOverLimit> Sections)
{
    /// <summary>Checks the import limits without producing an export file.</summary>
    [NotAnExport("Counts sections over the import limit; no workspace content.")]
    public static async Task<ExportLimits?> ForWorkspace(
        Guid workspaceId, ForeverAtlasDbContext db, IReadModels readModels, TimeProvider clock,
        IEventLog eventLog, IEventTypes eventTypes, IInstancesOf<IWorkspaceBackupSection> sections, IOptions<JsonOptions> json, CancellationToken cancellationToken)
    {
        if (StressWorkspace.Is(workspaceId)) return null;

        var reader = new WorkspaceExportReader(db, readModels, clock, json.Value.JsonSerializerOptions, sections);
        if (!await reader.IsActive(workspaceId)) return null;

        var farmSessions = new FarmSessionBackupReader(eventLog, eventTypes);
        return new(await reader.OverLimitAsync(workspaceId, cancellationToken, farmSessions));
    }
}
