using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.PlaySessions.Observing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.PlaySessions.Listing;

[ReadModel]
public record CharacterPlaySessions(PlayObservationId Id, WorkspaceId WorkspaceId, CharacterId CharacterId, PlaySessionReceipt[] Receipts)
{
    public static CharacterPlaySessions Reduce(PlaySessionsObserved observed, CharacterPlaySessions? current, EventContext context) =>
        new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.CharacterId,
            ExportedPlaySessions.Retain((current?.Receipts ?? []).Concat(observed.Receipts)));

    public static CharacterPlaySessions? Reduce(WorkspaceItemRemoved removed, CharacterPlaySessions? current) => null;
    public static CharacterPlaySessions? Reduce(PlayObservationRemovedWithWorkspace removed, CharacterPlaySessions? current) => null;

    internal ExportedPlaySessions ToExport() =>
        new(ExportedPlaySessions.CurrentVersion, SectionCompleteness.Partial, Receipts.Max(row => row.EndedAt), Receipts);
}

[ReadModel]
public record CharacterPlayReceipt(CharacterId CharacterId, CharacterName Name, bool IsDemo, PlaySessionReceipt Receipt)
{
    public static ISubject<IEnumerable<CharacterPlayReceipt>> PlayReceiptsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId),
            models.Observe<CharacterPlaySessions>(row => row.WorkspaceId == workspaceId),
            Compose).AsLiveQuery();

    internal static IEnumerable<CharacterPlayReceipt> Compose(IEnumerable<CharacterDetail> roster, IEnumerable<CharacterPlaySessions> observations)
    {
        var characters = roster.ToArray();
        var byCharacter = observations.ToLookup(row => row.CharacterId);
        foreach (var character in LinkedObservations.Active(characters))
        {
            var sessions = LinkedObservations.Members(character.Id, characters).SelectMany(id => byCharacter[id]).SelectMany(row => row.Receipts);
            foreach (var receipt in ExportedPlaySessions.Retain(sessions))
                yield return new(character.Id, character.Name, character.IsDemo, receipt);
        }
    }
}
