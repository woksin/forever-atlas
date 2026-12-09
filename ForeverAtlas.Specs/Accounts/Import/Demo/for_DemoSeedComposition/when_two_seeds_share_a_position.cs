using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Accounts.Import.Demo.for_DemoSeedComposition;

public class when_two_seeds_share_a_position : a_fixed_set_of_seeds
{
    Exception _exception = null!;

    async Task Because() => _exception = (await Catch.Exception(() =>
        DemoSeedComposition.Compose([new PositionedSeed(100, EventsOf(1)), new OtherPositionedSeed(100)], context)))!;

    [Fact] public void should_refuse_the_composition() => _exception.GetType().ShouldEqual(typeof(InvalidOperationException));

    [Fact] public void should_name_both_seeds() =>
        (_exception.Message.Contains(nameof(PositionedSeed)) && _exception.Message.Contains(nameof(OtherPositionedSeed))).ShouldBeTrue();
}
