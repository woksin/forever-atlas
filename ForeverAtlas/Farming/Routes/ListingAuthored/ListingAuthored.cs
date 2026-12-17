using System.Reactive.Linq;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.Routes.ListingAuthored;

[ReadModel]
public record AuthoredFarmRouteBook(WorkspaceId Id, AuthoredFarmRoute[] Routes)
{
    // A workspace cannot hit more routes than versions: every route has at least one version.
    public const int MaximumTotalVersions = 100;
    public const int MaximumRoutes = MaximumTotalVersions;

    public static AuthoredFarmRouteBook Reduce(FarmRouteVersionSaved saved, AuthoredFarmRouteBook? current, EventContext context)
    {
        var history = current?.Find(saved.RouteId)?.Versions ?? [];
        return Put(new(saved.RouteId, saved.Version.Id, [.. history, saved.Version]), current, context);
    }

    public static AuthoredFarmRouteBook? Reduce(FarmRouteCurrentVersionRestored restored, AuthoredFarmRouteBook? current, EventContext context) =>
        current?.Find(restored.RouteId) is { } route ? Put(route with { CurrentVersionId = restored.VersionId }, current, context) : current;

    public static AuthoredFarmRouteBook Reduce(FarmRouteHistoryRestored restored, AuthoredFarmRouteBook? current, EventContext context) =>
        Put(restored.ToAuthoredRoute(), current, context);

    public static AuthoredFarmRouteBook? Reduce(WorkspaceDeleted deleted, AuthoredFarmRouteBook? current) => null;

    internal AuthoredFarmRoute? Find(Guid routeId) => Routes.FirstOrDefault(route => route.Id == routeId);

    internal bool HasVersion(Guid versionId) => Routes.Any(route => route.Versions.Any(version => version.Id == versionId));

    static AuthoredFarmRouteBook Put(AuthoredFarmRoute route, AuthoredFarmRouteBook? current, EventContext context) =>
        new(current?.Id ?? new WorkspaceId(Guid.Parse(context.EventSourceId.Value)),
            [.. (current?.Routes ?? []).Where(existing => existing.Id != route.Id), route]);
}

public record FarmRouteResult(Guid VersionId, int FinishedSessions, int RatedSessions, long? MedianRealizedCopperPerHour,
    long? BestRealizedCopperPerHour);

[ReadModel]
public record AuthoredFarmRoutes(WorkspaceId Id, AuthoredFarmRoute[] Routes, FarmRouteResult[] Results)
{
    public static ISubject<IEnumerable<AuthoredFarmRoutes>> AuthoredFarmRoutesInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId),
            models.Observe<AuthoredFarmRouteBook>(book => book.Id == workspaceId),
            models.Observe<FarmSession>(session => session.WorkspaceId == workspaceId && !session.IsSample && session.AuthoredRouteVersionId != null),
            (workspaces, books, sessions) => List(workspaces.FirstOrDefault(), books.FirstOrDefault(), sessions))
            .AsLiveQuery();

    static IEnumerable<AuthoredFarmRoutes> List(WorkspaceContents? workspace, AuthoredFarmRouteBook? book, IEnumerable<FarmSession> sessions)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false }) yield break;
        var routes = book?.Routes ?? [];
        var members = workspace.CharacterIds.ToHashSet();
        var finished = sessions.Where(session => session.State == FarmSessionState.Ended && session.EndedAt is not null &&
            session.CharacterId is { } owner && members.Contains(owner.Value) && session.AuthoredRouteVersionId is not null)
            .ToLookup(session => session.AuthoredRouteVersionId!.Value);
        yield return new(workspace.Id, [.. routes.OrderBy(route => route.Versions[^1].Definition.Name, StringComparer.OrdinalIgnoreCase).ThenBy(route => route.Id)],
            [.. routes.SelectMany(route => route.Versions).Select(version => Result(version.Id, finished[version.Id]))]);
    }

    static FarmRouteResult Result(Guid versionId, IEnumerable<FarmSession> finished)
    {
        var sessions = finished.ToArray();
        var rates = sessions.Select(FarmSessionMath.RecordedRealizedRate).Where(rate => rate.HasValue)
            .Select(rate => rate.GetValueOrDefault()).Order().ToArray();
        if (rates.Length == 0) return new(versionId, sessions.Length, 0, null, null);
        var median = (long)Math.Round(((decimal)rates[(rates.Length - 1) / 2] + rates[rates.Length / 2]) / 2);
        return new(versionId, sessions.Length, rates.Length, median, rates[^1]);
    }
}
