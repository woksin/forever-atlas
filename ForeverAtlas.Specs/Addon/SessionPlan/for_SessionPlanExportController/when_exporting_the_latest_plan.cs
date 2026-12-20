using ForeverAtlas.Addon.SessionPlan;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Addon.SessionPlan.for_SessionPlanExportController;

public class when_exporting_the_latest_plan : Specification
{
    static readonly DateTimeOffset _now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    SavedSessionPlan[] _plans = null!;
    ILookup<string, string> _titles = null!;
    SessionPlanRows? _result;

    void Establish()
    {
        var workspace = WorkspaceId.New();
        var older = new SavedSessionPlan(new(Guid.NewGuid()), workspace, "market", "balanced", 60, 0, "v1",
            _now.AddHours(-2), _now.AddHours(1), null, "older", [new(Guid.NewGuid(), "old", 0, 60)], null, null, null);
        var latest = older with
        {
            Id = new(Guid.NewGuid()), EvaluatedAt = _now.AddHours(-1),
            Steps = [new(Guid.NewGuid(), "craft", 15, 5), new(Guid.NewGuid(), "farm", 0, 15)]
        };
        _plans = [older, latest];
        _titles = new Dictionary<string, string> { ["old"] = "Old step", ["craft"] = "Craft bolts", ["farm"] = "Farm Felwood" }
            .ToLookup(pair => pair.Key, pair => pair.Value);
    }

    void Because() => _result = SessionPlanExportController.Calculate(_plans, _titles, _now);

    [Fact]
    public void should_return_only_the_latest_steps_in_order() =>
        _result!.Steps.SequenceEqual([new("Farm Felwood", 0, 15), new("Craft bolts", 15, 5)]).ShouldBeTrue();
}
