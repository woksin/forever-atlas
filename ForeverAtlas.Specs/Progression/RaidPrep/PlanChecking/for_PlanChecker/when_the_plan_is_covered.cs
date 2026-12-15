using ForeverAtlas.Progression.RaidPrep.PlanChecking;

namespace ForeverAtlas.Specs.Progression.RaidPrep.PlanChecking.for_PlanChecker;

public class when_the_plan_is_covered : given.an_assigned_plan
{
    PlanCheckProblem[] _problems = [];

    void Establish()
    {
        Observe(100, "Oil", fresh: 6, complete: false);
        Observe(200, "Draught", fresh: 1, complete: true);
        Observe(300, "Potion", fresh: 5, complete: true);
    }

    void Because() => _problems = PlanChecker.Check(new(3, [new(100, "Oil", 2, [100]), new(200, "Drinks", 2, [200, 300])], []), character, holdings, catalog);

    [Fact] public void should_report_no_problems_when_even_lower_bounds_cover_all_runs() => _problems.ShouldBeEmpty();
}
