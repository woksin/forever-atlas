using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Progression.Leveling.Demo;

/// <summary>The demo characters' leveling targets, seeded after the queue in the workspace load.</summary>
public sealed class LevelingTargetsDemoSeed : IDemoSeed
{
    public int Position => 1005;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context)
    {
        var date = new TargetDate(DateOnly.FromDateTime(context.Now.AddDays(14).DateTime));
        EventForEventSourceId Target(string key, int level) => new(context.Workspace,
            new LevelingTargetSet(context.Workspace, StoredLevelingTarget.From(new(context.Character(key), new(level), date))));

        return Task.FromResult<IEnumerable<EventForEventSourceId>>([Target(Ember, 26), Target("demo-quill", 15), Target(Aster, 40)]);
    }
}
