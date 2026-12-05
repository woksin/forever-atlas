using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Agenda.Instances;

public record InstanceTrackerId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly InstanceTrackerId NotSet = new(Guid.Empty);

    /// <summary>
    /// One tracker per workspace. The entry limit is per game account, so entries of all the workspace's
    /// characters belong to one history; entries are independent facts that need no ordering guard.
    /// </summary>
    /// <param name="workspaceId">Workspace whose entries are tracked.</param>
    /// <returns>The same identity for the same workspace.</returns>
    public static InstanceTrackerId For(WorkspaceId workspaceId) => new(ObservationIdentifier.For("instance-entry-tracker", workspaceId));

    public static implicit operator InstanceTrackerId(Guid value) => new(value);
}
