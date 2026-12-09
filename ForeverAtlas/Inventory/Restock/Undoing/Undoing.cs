using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Inventory.Restock.Undoing;

/// <summary>
/// The player undid a save of a character's restock profile (ADR 0202). It carries the targets and the save time the
/// profile had before, so the profile and the age of its targets come back exactly. A missing save time means the
/// character had no profile before, and the profile is removed. Only the undo of a recent change appends this.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("restock-profile-save-undone")]
public record RestockProfileSaveUndone(WorkspaceId WorkspaceId, CharacterId CharacterId, RestockTarget[] Items, DateTimeOffset? SavedAt);
