namespace ForeverAtlas.Workspaces.Workspace;

public record WorkspaceName(string Value) : ConceptAs<string>(Value)
{
    public static readonly WorkspaceName NotSet = new(string.Empty);

    public static implicit operator WorkspaceName(string value) => new(value);
}
