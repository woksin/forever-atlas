using ForeverAtlas.Content.Fixture.Loading;
using ForeverAtlas.Content.Fixture.Loading.Demo;
using ForeverAtlas.Specs.Content.Fixture.Loading.Demo.given;

namespace ForeverAtlas.Specs.Content.Fixture.Loading.Demo.for_ContentFixtureDemoSeed;

public class when_seeding_the_demo : a_content_fixture_seed
{
    EventForEventSourceId[] _missing = [];
    EventForEventSourceId[] _loaded = [];
    EventForEventSourceId[] _direct = [];

    async Task Because()
    {
        _missing = [.. await new ContentFixtureDemoSeed().Seed(ContextWith(alreadyLoaded: false))];
        _loaded = [.. await new ContentFixtureDemoSeed().Seed(ContextWith(alreadyLoaded: true))];
        _direct = [.. (await LoadContentFixture.MissingSeeds(anchor, ContextWith(alreadyLoaded: false).Commands, CancellationToken.None)).Events];
    }

    [Fact] public void should_add_every_fixture_fact_that_loading_the_fixture_would() =>
        Shape(_missing).ShouldEqual(Shape(_direct));

    [Fact] public void should_add_nothing_when_the_fixture_is_already_loaded() => _loaded.ShouldBeEmpty();

    [Fact] public void should_sit_last_in_the_batch() => new ContentFixtureDemoSeed().Position.ShouldEqual(1100);

    static string[] Shape(IEnumerable<EventForEventSourceId> events) =>
        [.. events.Select(entry => $"{entry.EventSourceId}|{entry.Event.GetType().Name}")];
}
