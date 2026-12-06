using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import.Demo;

/// <summary>Feature-owned demo facts for a newly created demo workspace. Seeds do not append independently.</summary>
public interface IDemoSeed
{
    IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace, DateTimeOffset now);
}
