using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Pvp.Observing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Pvp.Overview;

[ReadModel]
public record PvpProgressRow(CharacterId Id, CharacterName Name, GameRegion Region, ExportedPvpProgress? Evidence)
{
    public static ISubject<IEnumerable<PvpProgressRow>> PvpProgressInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
            rm.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null && row.ArchivedAt == null && !row.IsLinkedAlias && !row.IsDemo),
            LinkedObservations.ObserveInWorkspace(workspaceId, rm, rm.Observe<CharacterPvpProgress>(row => row.WorkspaceId == workspaceId), row => row.Id,
                (id, rows) => LinkedObservations.Latest(rows, row => row.Evidence.ObservedAt) is { } latest ? latest with { Id = id } : null),
            Rows).AsLiveQuery();

    static IEnumerable<PvpProgressRow> Rows(IEnumerable<CharacterDirectoryEntry> characters, IEnumerable<CharacterPvpProgress> snapshots)
    {
        var byId = snapshots.ToDictionary(row => row.Id);
        return characters.OrderBy(row => row.Name.Value, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Id.Value)
            .Select(row =>
            {
                byId.TryGetValue(row.Id, out var snapshot);
                return new PvpProgressRow(row.Id, row.Name, row.Region, snapshot?.Evidence);
            }).ToArray();
    }
}
