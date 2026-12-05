using ForeverAtlas.Collections.Catalog.Coverage;

namespace ForeverAtlas.Specs.Collections.Catalog.Coverage.for_FixtureCollectibleCatalog;

public class when_requesting_coverage : Specification
{
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 2)]
    public void should_only_offer_synthetic_rows_in_demo_workspaces(bool isDemo, int fixtureCount) =>
        new FixtureCollectibleCatalog().ForWorkspace(isDemo).Count(entry => entry.Provenance.IsFixture).ShouldEqual(fixtureCount);
}
