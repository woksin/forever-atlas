using ForeverAtlas.Progression.RaidPrep.PlanChecking;

namespace ForeverAtlas.Specs.Progression.RaidPrep.PlanChecking.for_PlanChecker;

public class when_an_item_is_missing : given.an_assigned_plan
{
    PlanCheckProblem[] _problems = [];

    void Establish() => Observe(100, "Oil", fresh: 0, complete: true);

    void Because() => _problems = PlanChecker.Check(new(1, [new(100, "Oil", 2, [100])], []), character, holdings, catalog);

    [Fact] public void should_report_the_confirmed_missing_item_with_one_market_action() =>
        _problems.Single().ShouldEqual(new PlanCheckProblem(PlanCheckKind.Missing, 100, "Oil", 2, 0, new(PlanCheckActionCode.OpenMarketItem, "100")));
}
