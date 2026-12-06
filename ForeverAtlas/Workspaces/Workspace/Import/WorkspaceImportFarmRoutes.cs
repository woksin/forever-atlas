using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Routes.SavingAuthored;

namespace ForeverAtlas.Workspaces.Workspace.Import;

internal static class FarmRouteBackup
{
    internal static bool Valid(AuthoredFarmRoute[] routes) => routes.Length <= AuthoredFarmRouteBook.MaximumRoutes &&
        routes.All(route => route?.IsValid() == true) && routes.DistinctBy(route => route.Id).Count() == routes.Length &&
        routes.Sum(route => route.Versions.Length) <= AuthoredFarmRouteBook.MaximumTotalVersions &&
        routes.SelectMany(route => route.Versions).DistinctBy(version => version.Id).Count() == routes.Sum(route => route.Versions.Length);

    internal static bool SameHistory(AuthoredFarmRoute first, AuthoredFarmRoute second) =>
        first.CurrentVersionId == second.CurrentVersionId && first.Versions.Length == second.Versions.Length &&
        first.Versions.Zip(second.Versions).All(pair => pair.First.Id == pair.Second.Id &&
            pair.First.Definition.Normalized().SameAs(pair.Second.Definition.Normalized()));
}

public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        readonly HashSet<Guid> _availableRouteLinks = [];

        string? AddFarmRoutes()
        {
            var routes = export.FarmRoutes ?? [];
            if (!FarmRouteBackup.Valid(routes)) return $"The farm routes section {Invalid}";
            var existing = seed?.FarmRoutes ?? [];
            if (existing.Length + routes.Length > AuthoredFarmRouteBook.MaximumRoutes ||
                existing.Concat(routes).Sum(route => route.Versions.Length) > AuthoredFarmRouteBook.MaximumTotalVersions)
                return $"The farm routes section {Invalid}";

            // A skipped or conflicting route can still contain a version identical to one already held. Never link by ID alone.
            var held = existing.SelectMany(route => route.Versions.Select(version => (route.Id, version)))
                .ToDictionary(row => row.version.Id);
            foreach (var incoming in seed?.IncomingFarmRoutes ?? [])
                foreach (var version in incoming.Versions)
                    if (held.TryGetValue(version.Id, out var match) && match.Id == incoming.Id &&
                        version.Definition.Normalized().SameAs(match.version.Definition))
                        _availableRouteLinks.Add(version.Id);

            var routeIds = existing.Select(route => route.Id).ToHashSet();
            var versionIds = held.Keys.ToHashSet();
            foreach (var route in routes)
            {
                if (!routeIds.Add(route.Id) || route.Versions.Any(version => !versionIds.Add(version.Id))) return $"A farm route entry {Invalid}";
                Events.Add(new(workspace, new FarmRouteHistoryRestored(route.Normalized())));
                _availableRouteLinks.UnionWith(route.Versions.Select(version => version.Id));
            }
            if (routes.Length > 0) Sections.Add(new(WorkspaceImportSections.FarmRoutes, routes.Length, 0));
            return null;
        }
    }
}
