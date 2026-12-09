using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Performance.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Performance.History;

/// <summary>Retains recent observations even after Details rotates its local segments.</summary>
[ReadModel]
public record PerformanceHistory(CharacterId Id, WorkspaceId WorkspaceId, string Layout, DateTimeOffset FileModifiedAt, PerformanceRow[] Rows)
{
    public static PerformanceHistory Reduce(CharacterPerformanceObserved observed, PerformanceHistory? current, EventContext context)
    {
        if (current is not null && (current.WorkspaceId != observed.WorkspaceId || observed.FileModifiedAt < current.FileModifiedAt)) return current;
        return new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Layout, observed.FileModifiedAt,
            Merge(observed.Rows, current));
    }

    public static PerformanceHistory? Reduce(WorkspaceItemRemoved removed, PerformanceHistory? current) => null;
    public static PerformanceHistory? Reduce(CharacterRemovedWithWorkspace removed, PerformanceHistory? current) => null;

    internal static PerformanceRow[] Merge(PerformanceRow[] rows, PerformanceHistory? current) =>
        [.. rows.Concat(current?.Rows ?? []).DistinctBy(row => (row.EncounterId, row.EndedAt))
            .OrderByDescending(row => row.EndedAt).ThenBy(row => row.EncounterId).Take(PerformanceLimits.MaxRows)];
}
