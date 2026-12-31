using ForeverAtlas.Today.Planning;

namespace ForeverAtlas.Specs.Today.Planning.for_PlanningEngine;

public class when_dismissing_with_a_reason : Specification
{
    const string DismissedKey = "best";
    const string AlternateKey = "alternate";
    PlanningResult _before = null!;
    PlanningResult _after = null!;

    void Because()
    {
        var candidates = new[]
        {
            Candidate(DismissedKey, 300) with { ClaimKeys = ["same-return"] },
            Candidate(AlternateKey, 200) with { ClaimKeys = ["same-return"] },
            Candidate("another", 100)
        };
        var marks = new Dictionary<string, ActivityMark>(StringComparer.Ordinal);
        var context = new PlanningContext(DateTimeOffset.UnixEpoch, 30, null, 0, Objectives.LiquidGold, new(1, 0, 0, 0), 1, [], [], marks);
        _before = PlanningEngine.Plan(candidates, context);
        marks.Add(DismissedKey, new(false, true, null, null, HasDismissalReason: true));
        _after = PlanningEngine.Plan(candidates, context);
    }

    [Fact]
    public void should_keep_remaining_scores_and_ranks() =>
        _after.Activities.Select(row => (row.Key, row.Rank, row.Score)).ToArray()
            .ShouldEqual(_before.Activities.Where(row => row.Key != DismissedKey).Select(row => (row.Key, row.Rank, row.Score)).ToArray());

    [Fact]
    public void should_hide_the_dismissed_suggestion_and_let_the_alternate_into_the_plan()
    {
        Assert.Contains(_after.Hidden, row => row.Key == DismissedKey);
        Assert.Contains(_before.Plan.Steps, step => step.Key == DismissedKey);
        Assert.DoesNotContain(_after.Plan.Steps, step => step.Key == DismissedKey);
        Assert.Contains(_after.Plan.Steps, step => step.Key == AlternateKey);
    }

    static ActivityCandidate Candidate(string key, long copper) =>
        new(key, ActivityKinds.Farm, "fixture", new("fixture.title", key, []), "fixture", new("fixture.why", "fixture", []), key, 5, AdvisorConfidence.Observed)
        {
            Gold = new(copper, copper, copper, new("fixture.basis", "fixture", []))
        };
}
