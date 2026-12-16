using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Security;
using ForeverAtlas.Settings.MacroLibrary.Reporting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Settings.MacroLibrary.Viewing;

/// <summary>Retained readings in arrival order, newest first.</summary>
public sealed record MacroSourceHistory(MacroSourceKey Source, MacroLibraryVersion[] Versions);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback)]
public record MacroLibraryHistory(WorkspaceId Id, MacroSourceHistory[] Sources)
{
    public static ISubject<IEnumerable<MacroLibraryHistory>> MacroLibrariesForWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<MacroLibraryHistory>(history => history.Id == workspaceId).Select(rows => rows.Select(row => row with
        {
            Sources = [.. row.Sources.Select(source => source with { Versions = [.. source.Versions.Take(2)] })],
        })).AsLiveQuery();

    public static MacroLibraryHistory Reduce(MacroLibraryObserved observed, MacroLibraryHistory? current, EventContext context)
    {
        var sources = current?.Sources ?? [];
        var previous = sources.FirstOrDefault(history => history.Source == observed.Source)?.Versions ?? [];
        var updated = new MacroSourceHistory(observed.Source, [observed.Version, .. previous.Take(MacroLibraryReport.MaximumVersionsPerSource - 1)]);
        return new(new(Guid.Parse(context.EventSourceId.Value)), [.. sources.Where(history => history.Source != observed.Source), updated]);
    }

    public static MacroLibraryHistory? Reduce(WorkspaceDeleted deleted, MacroLibraryHistory? current) => null;
}
