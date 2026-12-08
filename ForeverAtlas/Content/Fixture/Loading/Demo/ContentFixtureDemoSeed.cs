using ForeverAtlas.Accounts.Import.Demo;

namespace ForeverAtlas.Content.Fixture.Loading.Demo;

/// <summary>The demo's synthetic content timeline; only what is not already loaded, as loading the fixture directly does.</summary>
public sealed class ContentFixtureDemoSeed : IDemoSeed
{
    public int Position => 1100;

    public async Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        (await LoadContentFixture.MissingSeeds(context.Now, context.Commands, context.Cancellation)).Events;
}
