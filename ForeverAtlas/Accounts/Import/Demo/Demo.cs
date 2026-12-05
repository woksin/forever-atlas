using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Accounts.Import.Demo;

[Command]
public record LoadDemoWorkspace
{
    public (WorkspaceId, IEnumerable<EventForEventSourceId>) Handle([GeneratedValue] WorkspaceId id, TimeProvider clock)
    {
        var export = DemoAccountFixture.Build(clock.GetUtcNow());
        return (id, [new(id, new WorkspaceCreated("Demo workspace", true)), .. ImportTranslation.Translate(id, export, isDemo: true),
            WorkspaceImportIndexed.For(id, export)]);
    }
}
