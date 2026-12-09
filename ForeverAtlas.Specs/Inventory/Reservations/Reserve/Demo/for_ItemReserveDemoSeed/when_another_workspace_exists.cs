using ForeverAtlas.Inventory.Reservations;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Inventory.Reservations.Reserve.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Inventory.Reservations.Reserve.Demo.for_ItemReserveDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new ItemReserveDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace_its_reserve_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString()).Append(ItemReserveId.For(otherWorkspace, 4338).ToString())).ShouldBeEmpty();

    [Fact] public void should_not_reserve_in_the_other_workspace() =>
        ((ItemReserveSet)_events.Single().Event).WorkspaceId.ShouldNotEqual(otherWorkspace);
}
