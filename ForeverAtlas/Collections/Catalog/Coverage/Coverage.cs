using System.Reactive.Linq;
using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Listing;

namespace ForeverAtlas.Collections.Catalog.Coverage;

public interface ICollectibleCatalogProvider
{
    IEnumerable<CollectibleSource> ForWorkspace(bool isDemo);
}

[ReadModel]
public record CollectibleSource(CollectionKind Kind, CollectibleId CollectibleId, CollectibleName Name, string SourceLabel,
    string Version, CatalogProvenance Provenance)
{
    public static ISubject<IEnumerable<CollectibleSource>> CollectionSourcesInWorkspace(WorkspaceId workspaceId, IReadModels rm, ICollectibleCatalogProvider catalog) =>
        rm.Observe<Workspace>(workspace => workspace.Id == workspaceId)
            .Select(workspaces => workspaces.SelectMany(workspace => catalog.ForWorkspace(workspace.IsDemo)))
            .AsLiveQuery();
}
