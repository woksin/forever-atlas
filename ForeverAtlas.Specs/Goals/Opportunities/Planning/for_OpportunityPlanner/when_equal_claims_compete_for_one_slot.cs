using ForeverAtlas.Collections.Goals;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Opportunities.Planning;

namespace ForeverAtlas.Specs.Goals.Opportunities.Planning.for_OpportunityPlanner;

public class when_equal_claims_compete_for_one_slot : Specification
{
    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public void should_choose_the_same_claim_regardless_of_input_order(int first, int second)
    {
        CollectionTarget[] targets = [new(CollectionKind.Mount, first, 20, null, null), new(CollectionKind.Mount, second, 20, null, null)];
        OpportunityPlanner.Plan(new ManualBlockSource(), targets, 20).Single().Claims.Single().CollectibleId.Value.ShouldEqual(1);
    }
}
