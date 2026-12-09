using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Roster.Roles;

/// <summary>A role the player assigns, never inferred from observations.</summary>
public enum CharacterRole
{
    Main = 0,
    Banker = 1,
    Crafter = 2,
    Farmer = 3
}

/// <summary>The player's complete role set, recorded on the character. An empty set clears the assignment.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-roles-set")]
public record CharacterRolesSet(CharacterRole[] Roles)
{
    public const int MaximumRoles = 4;

    internal static bool IsValid(CharacterRole[]? roles) => roles is { Length: <= MaximumRoles } &&
        roles.All(role => Enum.IsDefined(role)) && roles.Distinct().Count() == roles.Length;
}
