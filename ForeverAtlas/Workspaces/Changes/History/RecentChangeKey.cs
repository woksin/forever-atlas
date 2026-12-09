namespace ForeverAtlas.Workspaces.Changes.History;

/// <summary>
/// The stable key a slice gives the kind of change it contributes to Recent changes, for example one key per kind of
/// fact. It is what the screen uses to find the slice's description of the row, so a key is never reused or renamed.
/// </summary>
public record RecentChangeKey(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator RecentChangeKey(string value) => new(value);
}
