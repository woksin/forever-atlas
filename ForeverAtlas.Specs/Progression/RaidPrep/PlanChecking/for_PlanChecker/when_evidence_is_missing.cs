using ForeverAtlas.Progression.RaidPrep.PlanChecking;

namespace ForeverAtlas.Specs.Progression.RaidPrep.PlanChecking.for_PlanChecker;

public class when_evidence_is_missing : given.an_assigned_plan
{
    PlanCheckProblem[] _problems = [];

    void Establish()
    {
        Observe(100, "Oil", fresh: 1, complete: false);
        holdings[200] = new(1, true);
        holdings[300] = new(5, false);
    }

    void Because() => _problems = PlanChecker.Check(new(1, [new(100, "Oil", 2, [100]), new(200, "Draught", 2, [200]), new(300, "Flask", 2, [300])], []), character, holdings, catalog);

    [Fact] public void should_not_treat_a_low_partial_count_as_a_shortage() =>
        _problems.Single(problem => problem.ItemId == 100).ShouldEqual(new PlanCheckProblem(PlanCheckKind.CannotCheck, 100, "Oil", 2, 1,
            new(PlanCheckActionCode.ReviewInventory, character.Id.Value.ToString()), PlanCheckReason.StockNotConfirmed));

    [Fact] public void should_not_call_an_item_missing_from_the_catalog_short() =>
        _problems.Single(problem => problem.ItemId == 200).ShouldEqual(new PlanCheckProblem(PlanCheckKind.CannotCheck, 200, "Draught", 2, 1,
            new(PlanCheckActionCode.OpenMarketItem, "200"), PlanCheckReason.ItemNotObserved));

    [Fact] public void should_pass_an_unobserved_item_when_held_stock_covers_the_need() =>
        _problems.Any(problem => problem.ItemId == 300).ShouldBeFalse();
}
