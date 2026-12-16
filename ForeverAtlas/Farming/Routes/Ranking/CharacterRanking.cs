using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Farming.Routes.Ranking;

/// <summary>The best eligible route at the character's observed level, with its inclusive level horizon.</summary>
[ReadModel]
public record FarmRouteHeadline(int? ObservedLevel, FarmRouteRanking? BestRoute, int? BestThroughLevel)
{
    /// <summary>Uses the workspace ranking and the selected character's latest directory level.</summary>
    public static ISubject<FarmRouteHeadline> RouteHeadlineForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels rm) =>
        FarmRouteRanking.RankingForWorkspace(workspaceId, rm)
            .CombineLatest(
                PinnedSections.Observe(workspaceId, rm)
                    .Select(characters => characters.FirstOrDefault(character => character.Id == characterId)?.Level)
                    .DistinctUntilChanged(),
                CharacterRanking.Resolve)
            .AsLiveQuery();
}

static class CharacterRanking
{
    internal static FarmRouteHeadline Resolve(IEnumerable<FarmRouteRanking> ranking, int? observedLevel)
    {
        if (observedLevel is null or <= 0) return new(null, null, null);

        var routes = ranking.ToArray();
        var best = routes.Where(route => route.RequiredLevel is null || route.RequiredLevel <= observedLevel).MinBy(route => route.Rank);
        if (best is null) return new(observedLevel, null, null);

        var nextBetterLevel = routes
            .Where(route => route.RequiredLevel > observedLevel && route.EstimateCopperPerHour > best.EstimateCopperPerHour)
            .Min(route => route.RequiredLevel);
        return new(observedLevel, best, nextBetterLevel - 1);
    }
}
