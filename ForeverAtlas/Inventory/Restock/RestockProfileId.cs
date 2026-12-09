using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Restock;

public record RestockProfileId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static readonly RestockProfileId NotSet = new(Guid.Empty);

    /// <summary>One profile per character, so saving again replaces it.</summary>
    public static RestockProfileId For(WorkspaceId workspaceId, CharacterId characterId) =>
        new(ObservationIdentifier.For("restock-profile", workspaceId, characterId.Value.ToString("N")));

    public static implicit operator RestockProfileId(Guid value) => new(value);
}

/// <summary>
/// How many units of one item a character wants to hold. The name is the one the player chose or entered;
/// Atlas ships no list of restock items.
/// </summary>
public record RestockTarget(int ItemId, string ItemName, int TargetQuantity, string? Note);
