using Cratis.Chronicle.Events;
using Cratis.Chronicle.Observation;
using Cratis.Chronicle.Reactors;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Progression.Leveling.Demo;

[Reactor("leveling-targets-for-demo-workspace")]
public sealed class OnDemoWorkspaceCreated : IReactor
{
    [OnceOnly]
    public IEnumerable<EventForEventSourceId> Created(WorkspaceCreated created, EventContext context)
    {
        if (!created.IsDemo || created.Name.Value != LoadDemoWorkspace.FixtureName) yield break;
        var workspace = new WorkspaceId(Guid.Parse(context.EventSourceId.Value));
        var date = new TargetDate(DateOnly.FromDateTime(context.Occurred.UtcDateTime.AddDays(14)));
        foreach (var (key, level) in new[] { (Ember, 26), ("demo-quill", 15), (Aster, 40) })
            yield return new(CharacterId.For(workspace, Alias, key), new LevelingTargetSet(workspace, new(level), date));
    }
}
