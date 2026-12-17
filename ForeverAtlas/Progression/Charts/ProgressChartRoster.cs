using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Charts;

/// <summary>Scope legacy history reads to an active character and its aliases in the requested workspace.</summary>
internal static class ProgressChartRoster
{
    internal static IObservable<CharacterId[]> ObserveMembers(WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == workspaceId && row.Id == characterId && row.RetiredAt == null),
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.LinkedInto == characterId),
            (directory, aliases) => directory.Any() ? LinkedObservations.Members(characterId, aliases) : [])
            .DistinctUntilChanged(ids => string.Join(',', ids.Select(id => id.Value)));
}
