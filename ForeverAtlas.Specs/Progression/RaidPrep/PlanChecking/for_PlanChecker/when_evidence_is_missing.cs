using ForeverAtlas.Progression.RaidPrep.PlanChecking;

namespace ForeverAtlas.Specs.Progression.RaidPrep.PlanChecking.for_PlanChecker;

public class when_evidence_is_missing : given.an_assigned_plan
{
    PlanCheckProblem[] _problems = [];

    void Establish()
    {
        Observe(100, "Oil", fresh: 1, complete: false);
        holdings[200] = new(3, true);
    }

    void Because() => _problems = PlanChecker.Check(new(1, [new(100, "Oil", 2, [100]), new(200, "Draught", 2, [200])], []), character, holdings, catalog);

    [Fact] public void should_not_treat_a_low_partial_count_as_a_shortage() =>
        _problems.Single(problem => problem.ItemId == 100).ShouldEqual(new PlanCheckProblem(PlanCheckKind.CannotCheck, 100, "Oil", 2, 1,
            new(PlanCheckActionCode.ReviewInventory, character.Id.Value.ToString()), PlanCheckReason.StockNotConfirmed));

    [Fact] public void should_not_pass_an_item_missing_from_the_catalog() =>
        _problems.Single(problem => problem.ItemId == 200).ShouldEqual(new PlanCheckProblem(PlanCheckKind.CannotCheck, 200, "Draught", 2, 3,
            new(PlanCheckActionCode.OpenMarketItem, "200"), PlanCheckReason.ItemNotObserved));
}
