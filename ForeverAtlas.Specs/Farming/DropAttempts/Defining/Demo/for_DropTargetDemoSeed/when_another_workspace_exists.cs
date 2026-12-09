using ForeverAtlas.Farming.DropAttempts;
using ForeverAtlas.Farming.DropAttempts.Defining;
using ForeverAtlas.Farming.DropAttempts.Defining.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Farming.DropAttempts.Defining.Demo.for_DropTargetDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DropTargetDemoSeed().Seed(context)];

    [Fact] public void should_not_target_an_id_derived_from_the_other_workspace() =>
        _events.Select(entry => entry.EventSourceId.ToString())
            .Contains(otherContext.IdFor("drop-target", "sample-observatory-lens").ToString()).ShouldBeFalse();

    [Fact] public void should_not_name_the_other_workspace() =>
        _events.Any(entry => ((DropTargetDefined)entry.Event).WorkspaceId == otherWorkspace).ShouldBeFalse();
}
