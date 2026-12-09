using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.RealmClock.Reading;

/// <summary>The latest realm clock observation on a character, not a live clock.</summary>
[ReadModel]
public record CharacterRealmClock(CharacterId Id, WorkspaceId WorkspaceId, GameRegion Region, ExportedRealmClock Reading)
{
    public static ISubject<IEnumerable<CharacterRealmClock>> RealmClocksInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<CharacterRealmClock>(row => row.WorkspaceId == workspaceId)
            .Select(LatestPerRealm)
            .AsLiveQuery();

    static IEnumerable<CharacterRealmClock> LatestPerRealm(IEnumerable<CharacterRealmClock> rows) =>
        rows.OrderByDescending(row => row.Reading.ObservedAt).ThenBy(row => row.Id.Value)
            .DistinctBy(row => (row.Region, row.Reading.Realm)).ToArray();

    public static CharacterRealmClock Reduce(RealmClockObserved observed, CharacterRealmClock? current, EventContext context) =>
        current is not null && current.Reading.ObservedAt >= observed.Reading.ObservedAt ? current :
            new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Region, observed.Reading);

    public static CharacterRealmClock? Reduce(WorkspaceItemRemoved removed, CharacterRealmClock? current) => null;
    public static CharacterRealmClock? Reduce(CharacterRemovedWithWorkspace removed, CharacterRealmClock? current) => null;
}
