using ForeverAtlas.Inventory.Reservations;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Inventory.Reservations.Reserve.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Inventory.Reservations.Reserve.Demo.for_ItemReserveDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new ItemReserveDemoSeed().Seed(context)];

    [Fact] public void should_follow_the_mail_routing_rule() =>
        new ItemReserveDemoSeed().Position.ShouldEqual(110);

    [Fact] public void should_reserve_on_the_workspaces_derived_reserve_id() =>
        _events.Select(entry => entry.EventSourceId.ToString())
            .ShouldEqual(new[] { ItemReserveId.For(workspace, 4338).ToString() });

    [Fact] public void should_earmark_five_mageweave_cloth_for_tailoring() =>
        $"{Reserve.WorkspaceId}|{Reserve.ItemId}|{Reserve.Quantity}|{Reserve.Earmark}"
            .ShouldEqual($"{workspace}|4338|5|Sample tailoring stock");

    ItemReserveSet Reserve => (ItemReserveSet)_events.Single().Event;
}
