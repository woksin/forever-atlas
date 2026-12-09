using ForeverAtlas.Content.Fixture.Loading.Demo;
using ForeverAtlas.Specs.Content.Fixture.Loading.Demo.given;

namespace ForeverAtlas.Specs.Content.Fixture.Loading.Demo.for_ContentFixtureDemoSeed;

public class when_another_workspace_exists : a_content_fixture_seed
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new ContentFixtureDemoSeed().Seed(ContextWith(alreadyLoaded: false))];

    [Fact] public void should_target_only_the_fixed_fixture_facts_and_announcements() =>
        _events.Select(entry => entry.EventSourceId.ToString())
            .Intersect(otherContext.Characters.Values.Select(character => character.ToString())
                .Concat([workspace.ToString(), otherWorkspace.ToString(), context.Batch.ToString()])).ShouldBeEmpty();
}
