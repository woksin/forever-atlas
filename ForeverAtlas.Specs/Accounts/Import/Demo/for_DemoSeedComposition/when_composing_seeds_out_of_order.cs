using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Accounts.Import.Demo.for_DemoSeedComposition;

public class when_composing_seeds_out_of_order : a_fixed_set_of_seeds
{
    readonly EventForEventSourceId[] _first = EventsOf(1);
    readonly EventForEventSourceId[] _second = EventsOf(2);
    readonly EventForEventSourceId[] _third = EventsOf(1);
    EventForEventSourceId[] _result = [];

    async Task Because() => _result =
    [
        .. await DemoSeedComposition.Compose([new PositionedSeed(300, _third), new PositionedSeed(100, _first), new PositionedSeed(200, _second)], context)
    ];

    [Fact] public void should_append_the_seeds_in_position_order_as_contiguous_blocks() =>
        _result.ShouldEqual(_first.Concat(_second).Concat(_third).ToArray());
}
