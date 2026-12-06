using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Accounts.Import.Demo;

internal static class DemoRosterPlans
{
    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace)
    {
        var aster = CharacterId.For(workspace, Alias, Aster);
        var ember = CharacterId.For(workspace, Alias, Ember);
        yield return new(aster, new RosterPlanSet(workspace, new(["alchemy"], ["cooking", "first aid"], [CharacterRole.Main, CharacterRole.Crafter])));
        yield return new(ember, new RosterPlanSet(workspace, new(["tailoring"], [], [CharacterRole.Crafter])));
    }
}
