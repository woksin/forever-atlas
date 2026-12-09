using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Workshop.Demo.Load;

/// <summary>
/// Creates a separate demo workspace with synthetic characters, holdings, professions, one reserve and one
/// recorded cooldown, so the Inventory, Professions and Workshop screens have something to show.
/// </summary>
[Command]
public record LoadWorkshopDemo
{
    public (WorkspaceId, IEnumerable<EventForEventSourceId>) Handle([GeneratedValue] WorkspaceId id, TimeProvider clock) =>
        (id, [
            new(id, new WorkspaceCreated(WorkshopDemoFixture.WorkspaceName, true)),
            .. WorkshopDemoFixture.Events(id, clock.GetUtcNow())
        ]);
}
