using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Accounts.Import.Demo;

[Command]
public record LoadDemoWorkspace
{
    public (WorkspaceId, IEnumerable<EventForEventSourceId>) Handle([GeneratedValue] WorkspaceId id, TimeProvider clock) =>
        (id, [
            new(id, new WorkspaceCreated("Demo workspace", true)),
            .. ImportTranslation.Translate(id, DemoAccountFixture.Build(clock.GetUtcNow()), isDemo: true)
        ]);
}
