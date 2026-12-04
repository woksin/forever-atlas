namespace ForeverAtlas.Workspaces;

public record WorkspaceId(Guid Value) : EventSourceId<Guid>(Value), IGeneratable<WorkspaceId>
{
    public static readonly WorkspaceId NotSet = new(Guid.Empty);

    public static WorkspaceId New() => new(Guid.NewGuid());

    public static implicit operator WorkspaceId(Guid value) => new(value);
}
