using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Collections.Catalog.Coverage;

/// <summary>Invented content for the demo workspace. Never offered as evidence about a game build.</summary>
public class FixtureCollectibleCatalog : ICollectibleCatalogProvider
{
    static readonly CatalogProvenance _provenance = new("Project-authored sample", new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        "fixture-0", "Project fixture (MIT)", true);

    public IEnumerable<CollectibleSource> ForWorkspace(bool isDemo) => isDemo ?
    [
        new(CollectionKind.Mount, 990001, "Sample glider", "Fixture observatory visit", "collections-fixture-1", _provenance),
        new(CollectionKind.Pet, 990002, "Sample moth", "Fixture observatory visit", "collections-fixture-1", _provenance)
    ] : [];
}
