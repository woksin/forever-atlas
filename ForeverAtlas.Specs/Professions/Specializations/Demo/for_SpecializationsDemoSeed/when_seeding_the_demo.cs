using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Recipes.Bands;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Professions.Specializations.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Professions.Specializations.Demo.for_SpecializationsDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new SpecializationsDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_vendor_sightings() =>
        new SpecializationsDemoSeed().Position.ShouldEqual(150);

    [Fact] public void should_observe_the_known_recipe_then_the_difficulty_bands() =>
        _events.Select(entry => entry.Event.GetType().Name).ShouldEqual(new[]
        {
            nameof(KnownRecipeObserved), nameof(RecipeDifficultyBandsObserved)
        });

    [Fact] public void should_target_the_same_streams_as_the_demo_specializations() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldEqual(
            DemoSpecializations.Events(workspace, context.Character(DemoAccountFixture.Aster), context.Batch, anchor.AddHours(-2))
                .Select(entry => entry.EventSourceId.ToString()));

    [Fact] public void should_observe_the_sample_recipe_two_hours_before_the_anchor() =>
        $"{((KnownRecipeObserved)_events[0].Event).Recipe.Name}|{((KnownRecipeObserved)_events[0].Event).ObservedAt:o}".ShouldEqual(
            $"Sample reinforced stitch|{anchor.AddHours(-2):o}");
}
