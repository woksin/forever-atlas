namespace ForeverAtlas.Goals.Tree;

/// <summary>
/// Identity of one goal inside a workspace's goal tree. It is a plain concept, not an event source:
/// goals live on the workspace's event source.
/// </summary>
public record AccountGoalId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static readonly AccountGoalId NotSet = new(Guid.Empty);

    public static implicit operator AccountGoalId(Guid value) => new(value);
}
