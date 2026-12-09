using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workspaces.Changes.History;

/// <summary>
/// A slice history that can identify workspace streams even after their own read models have been removed.
/// </summary>
public interface IWorkspaceStreamHistory
{
    /// <summary>Gets the streams in the workspace's retained history, each with the removal fact of its stream family, independently of the Recent changes window.</summary>
    /// <param name="workspace">The workspace being deleted.</param>
    /// <param name="models">The read models to read.</param>
    /// <returns>The workspace's streams retained by this history.</returns>
    Task<IEnumerable<RemovedStream>> GetStreams(WorkspaceId workspace, IReadModels models);
}
