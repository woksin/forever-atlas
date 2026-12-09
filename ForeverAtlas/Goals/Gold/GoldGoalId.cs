namespace ForeverAtlas.Goals.Gold;

/// <summary>
/// Identity of one gold goal inside a workspace's goal book. It is a plain concept, not an event source:
/// goals live on the workspace's event source.
/// </summary>
public record GoldGoalId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static readonly GoldGoalId NotSet = new(Guid.Empty);

    public static implicit operator GoldGoalId(Guid value) => new(value);
}
