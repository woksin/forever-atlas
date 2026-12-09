using ForeverAtlas.Farming.DropAttempts;
using ForeverAtlas.Farming.DropAttempts.Defining;
using ForeverAtlas.Farming.DropAttempts.Defining.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Farming.DropAttempts.Defining.Demo.for_DropTargetDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DropTargetDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_ledger_entries() =>
        new DropTargetDemoSeed().Position.ShouldEqual(530);

    [Fact] public async Task should_define_exactly_one_target_on_a_fresh_source()
    {
        var first = Assert.Single(_events).EventSourceId;
        var second = Assert.Single(await new DropTargetDemoSeed().Seed(context)).EventSourceId;
        Guid.TryParse(first.Value, out var id).ShouldBeTrue();
        Assert.NotEqual(Guid.Empty, id);
        Assert.NotEqual(first, second);
    }

    [Fact] public void should_define_the_sample_observatory_lens_on_the_demo_instance() =>
        ((DropTargetDefined)_events[0].Event).ShouldEqual(new DropTargetDefined(workspace, 9952012, "Sample observatory lens",
            AttemptBasis.InstanceEntry, "Fixture Sunken Hall", "sample-sunken-hall-solo", null, null, export.ExportedAt.AddDays(-7)));
}
