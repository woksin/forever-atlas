using System.Reactive.Linq;
using Cratis.Arc.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Accounts.Import.SavedVariables;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import.AdapterDrift.Reporting;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("adapter-layout-drift-detected")]
public record AdapterLayoutDriftDetected(string AdapterId, LayoutDifference[] Differences);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("pinned-adapter-import-accepted")]
public record PinnedAdapterImportAccepted(string AdapterId);

[ReadModel]
public record AdapterDriftFinding(string AdapterId, string Adapter, LayoutDifference[] Differences, DateTimeOffset? LastGoodImport)
{
    public static ISubject<IEnumerable<AdapterDriftFinding>> AdapterDriftForWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<AdapterDriftReport>(report => report.Id == workspaceId)
            .CombineLatest(ImportBatch.ImportHistory(workspaceId, models), (reports, batches) =>
                AdapterDriftReport.Findings(reports.FirstOrDefault(), batches).AsEnumerable()).AsLiveQuery();
}

public record AdapterLayoutState(string AdapterId, LayoutDifference[] Differences, DateTimeOffset? DriftAt, DateTimeOffset? AcceptedAt);

/// <summary>One workspace-local status per pinned adapter; neither raw input nor captured rows are retained.</summary>
[ReadModel]
public record AdapterDriftReport(WorkspaceId Id, AdapterLayoutState[] Adapters)
{
    public static AdapterDriftReport? Reduce(WorkspaceDeleted deleted, AdapterDriftReport? current) => null;

    public static AdapterDriftReport Reduce(AdapterLayoutDriftDetected detected, AdapterDriftReport? current, EventContext context) =>
        Replace(current, detected.AdapterId, context, old => old with { Differences = detected.Differences, DriftAt = context.Occurred });

    public static AdapterDriftReport Reduce(PinnedAdapterImportAccepted accepted, AdapterDriftReport? current, EventContext context) =>
        Replace(current, accepted.AdapterId, context, old => old with { AcceptedAt = context.Occurred });

    internal static AdapterDriftFinding[] Findings(AdapterDriftReport? report, IEnumerable<ImportBatch> batches)
    {
        var history = batches.ToArray();
        return [.. (report?.Adapters ?? []).Where(state => state.DriftAt.HasValue)
            .Select(state => (Finding: For(state.AdapterId, state.Differences, report, history), state.DriftAt))
            .Where(row => row.Finding.LastGoodImport is null || row.Finding.LastGoodImport < row.DriftAt)
            .Select(row => row.Finding)
            .OrderBy(finding => finding.Adapter, StringComparer.Ordinal)];
    }

    internal static AdapterDriftFinding For(string adapterId, LayoutDifference[] differences, AdapterDriftReport? report, IEnumerable<ImportBatch> batches)
    {
        var sourceName = adapterId switch { "novaworldbuffs" => NovaWorldBuffsSavedVariablesNormalizer.SourceId, _ => adapterId };
        var batchAt = batches.Where(batch => !batch.IsDemo && string.Equals(batch.SourceName.Value, sourceName, StringComparison.OrdinalIgnoreCase))
            .Select(batch => (DateTimeOffset?)batch.ImportedAt).Max();
        var acceptedAt = report?.Adapters.FirstOrDefault(state => state.AdapterId == adapterId)?.AcceptedAt;
        var lastGood = Nullable.Compare(batchAt, acceptedAt) >= 0 ? batchAt : acceptedAt;
        return new(adapterId, PinnedLayouts.For(adapterId)?.Name ?? adapterId, differences, lastGood);
    }

    static AdapterDriftReport Replace(AdapterDriftReport? current, string adapterId, EventContext context, Func<AdapterLayoutState, AdapterLayoutState> replace)
    {
        var states = current?.Adapters ?? [];
        var state = states.FirstOrDefault(item => item.AdapterId == adapterId) ?? new(adapterId, [], null, null);
        return new(new(Guid.Parse(context.EventSourceId.Value)), [.. states.Where(item => item.AdapterId != adapterId), replace(state)]);
    }
}
