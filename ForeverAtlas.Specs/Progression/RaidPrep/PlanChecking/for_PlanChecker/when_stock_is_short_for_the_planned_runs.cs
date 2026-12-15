using ForeverAtlas.Progression.RaidPrep.PlanChecking;

namespace ForeverAtlas.Specs.Progression.RaidPrep.PlanChecking.for_PlanChecker;

public class when_stock_is_short_for_the_planned_runs : given.an_assigned_plan
{
    PlanCheckProblem[] _problems = [];

    void Establish() => Observe(100, "Oil", fresh: 5, complete: true);

    void Because() => _problems = PlanChecker.Check(new(3, [new(100, "Oil", 2, [100])], []), character, holdings, catalog);

    [Fact] public void should_report_what_is_held_against_the_need_for_all_runs() =>
        _problems.Single().ShouldEqual(new PlanCheckProblem(PlanCheckKind.Short, 100, "Oil", 6, 5, new(PlanCheckActionCode.OpenMarketItem, "100")));
}
