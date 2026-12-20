namespace ForeverAtlas.Groups.Members;

/// <summary>The opaque identity of a local group member. It carries no label; the label lives only in the private store.</summary>
/// <param name="Value">The identity.</param>
public record GroupMemberId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static readonly GroupMemberId NotSet = new(Guid.Empty);
}
