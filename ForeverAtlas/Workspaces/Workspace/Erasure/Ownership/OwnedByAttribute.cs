namespace ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

/// <summary>Declares how workspace erasure identifies the owner of this persisted fact.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class OwnedByAttribute(EventOwnership ownership) : Attribute
{
    public EventOwnership Ownership { get; } = ownership;
}
