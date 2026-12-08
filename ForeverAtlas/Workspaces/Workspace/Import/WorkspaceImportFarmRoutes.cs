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
