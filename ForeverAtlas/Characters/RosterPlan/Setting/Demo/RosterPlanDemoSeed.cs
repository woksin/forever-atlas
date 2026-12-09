using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.RosterPlan.Setting.Demo;

/// <summary>The demo's roster plans for the tailor and the courier.</summary>
public sealed class RosterPlanDemoSeed : IDemoSeed
{
    public int Position => 900;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var aster = context.Character(DemoAccountFixture.Aster);
        var ember = context.Character(DemoAccountFixture.Ember);
        yield return new(aster, new RosterPlanSet(context.Workspace, new(["alchemy"], ["cooking", "first aid"], [CharacterRole.Main, CharacterRole.Crafter])));
        yield return new(ember, new RosterPlanSet(context.Workspace, new(["tailoring"], [], [CharacterRole.Crafter])));
    }
}
