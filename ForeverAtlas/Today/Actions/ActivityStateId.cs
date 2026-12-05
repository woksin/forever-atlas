using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Today.Actions;

/// <summary>
/// Identity of what the player did with one activity in one workspace.
/// </summary>
public record ActivityStateId(Guid Value) : EventSourceId<Guid>(Value)
{
    public const int MaximumKeyLength = 200;

    public static readonly ActivityStateId NotSet = new(Guid.Empty);

    /// <summary>
    /// One state per workspace and activity key, so every action on the same activity lands on the same stream.
    /// </summary>
    /// <param name="workspaceId">Workspace the activity was suggested in.</param>
    /// <param name="activityKey">Stable key of the activity.</param>
    /// <returns>The same identity for the same activity.</returns>
    public static ActivityStateId For(WorkspaceId workspaceId, string activityKey) =>
        new(ObservationIdentifier.For("activity-state", workspaceId, activityKey));

    /// <summary>
    /// The event source of a command on an activity, or unspecified while the command is incomplete.
    /// </summary>
    /// <param name="workspaceId">Workspace of the command.</param>
    /// <param name="activityKey">Activity key of the command.</param>
    /// <returns>The event source id.</returns>
    public static EventSourceId SourceFor(WorkspaceId? workspaceId, string? activityKey) =>
        workspaceId is not null && !string.IsNullOrWhiteSpace(activityKey) ? For(workspaceId, activityKey) : EventSourceId.Unspecified;

    public static implicit operator ActivityStateId(Guid value) => new(value);
}
