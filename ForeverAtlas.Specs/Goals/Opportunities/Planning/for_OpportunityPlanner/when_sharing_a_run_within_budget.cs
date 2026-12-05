using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Opportunities.Planning;

namespace ForeverAtlas.Specs.Goals.Opportunities.Planning.for_OpportunityPlanner;

public class when_sharing_a_run_within_budget : Specification
{
    PlannedBlock[] _blocks = [];

    void Because() => _blocks = [.. OpportunityPlanner.Plan(new ManualBlockSource(),
        [new(CollectionKind.Pet, 1, 20, 7, null), new(CollectionKind.Mount, 2, 25, 7, null),
         new(CollectionKind.Pet, 3, 25, null, null), new(CollectionKind.Other, 4, 5, null, DateTimeOffset.UnixEpoch)], 30)];

    [Fact] public void should_charge_once_for_the_shared_run() => _blocks.Single().Minutes.ShouldEqual(25);
    [Fact] public void should_serve_both_pending_claims() => _blocks.Single().Claims.Length.ShouldEqual(2);
    [Fact] public void should_choose_the_run_over_the_solo_goal() => _blocks.Single().SharedRun.ShouldEqual(7);
}
