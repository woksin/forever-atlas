using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Deaths.Observing;

/// <summary>One character's retained client death log, most recent first.</summary>
[ReadModel]
public record CharacterDeaths(CharacterId Id, WorkspaceId WorkspaceId, DateTimeOffset ObservedAt, ObservedDeath[] Records)
{
    public static ISubject<IEnumerable<CharacterDeaths>> DeathsForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels rm) =>
        LinkedObservations.ObserveFor(characterId, rm,
            ids => rm.Observe<CharacterDeaths>(row => row.WorkspaceId == workspaceId && ids.Contains(row.Id)), row => row.Id,
            rows => LinkedObservations.Latest(rows, row => row.ObservedAt) is { } latest ? latest with
            {
                Id = characterId,
                Records = [.. rows.SelectMany(row => row.Records).DistinctBy(row => row.RecordId, StringComparer.Ordinal)
                    .OrderByDescending(row => row.At).ThenBy(row => row.RecordId, StringComparer.Ordinal)]
            } : null).AsLiveQuery();

    public static CharacterDeaths Reduce(DeathsObserved observed, CharacterDeaths? current, EventContext context)
    {
        var records = (current?.Records ?? []).Concat(observed.Records).DistinctBy(row => row.RecordId, StringComparer.Ordinal)
            .OrderByDescending(row => row.At).ThenBy(row => row.RecordId, StringComparer.Ordinal).Take(ExportedDeaths.MaximumEntries);
        var observedAt = current is not null && current.ObservedAt > observed.ObservedAt ? current.ObservedAt : observed.ObservedAt;
        return new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observedAt, [.. records]);
    }

    public static CharacterDeaths? Reduce(WorkspaceItemRemoved removed, CharacterDeaths? current) => null;
    public static CharacterDeaths? Reduce(CharacterRemovedWithWorkspace removed, CharacterDeaths? current) => null;
}
