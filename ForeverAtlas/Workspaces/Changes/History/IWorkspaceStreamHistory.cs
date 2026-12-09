using Cratis.Chronicle.ReadModels;

namespace ForeverAtlas.Workspaces.Changes.History;

/// <summary>
/// A slice history that can identify workspace streams even after their own read models have been removed.
/// </summary>
public interface IWorkspaceStreamHistory
{
    /// <summary>Gets stream ids from the workspace's retained history, independently of the Recent changes window.</summary>
    /// <param name="workspace">The workspace being deleted.</param>
    /// <param name="models">The read models to read.</param>
    /// <returns>The workspace's streams retained by this history.</returns>
    Task<IEnumerable<Guid>> GetStreamIds(WorkspaceId workspace, IReadModels models);
}
