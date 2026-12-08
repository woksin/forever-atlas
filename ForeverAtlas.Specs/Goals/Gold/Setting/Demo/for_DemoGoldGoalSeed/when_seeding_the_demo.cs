using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Gold.Setting;
using ForeverAtlas.Goals.Gold.Setting.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Goals.Gold.Setting.Demo.for_DemoGoldGoalSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoGoldGoalSeed().Seed(context)];

    [Fact] public void should_sit_after_the_activity_seeds() => new DemoGoldGoalSeed().Position.ShouldEqual(240);

    [Fact] public void should_set_one_sample_goal_on_the_workspace() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldEqual(new[] { workspace.ToString() });

    [Fact] public void should_set_the_sample_expedition_fund() =>
        Goal().ShouldEqual(("Sample expedition fund", 1_500_000L, (CharacterId?)null, (DateTimeOffset?)anchor.AddDays(18), 7, (int?)30));

    [Fact] public void should_derive_the_goal_id_from_the_workspace() =>
        ((GoldGoalSet)_events[0].Event).GoalId.Value.ShouldEqual(context.IdFor("gold-goal", "sample-expedition-fund"));

    (string, long, CharacterId?, DateTimeOffset?, int, int?) Goal()
    {
        var set = (GoldGoalSet)_events[0].Event;
        return (set.Name, set.TargetCopper, set.CharacterId, set.Deadline, set.PaceWindowDays, set.DailyMinutes);
    }
}
