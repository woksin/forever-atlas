using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Identity;

/// <summary>
/// The player confirmed that two roster entries are one character (ADR 0160). Recorded on the workspace, where
/// imports read it: later observations of the alias are recorded on the kept character.
/// </summary>
/// <param name="KeptCharacterId">The entry that stays on the roster, with its history, goals and pins.</param>
/// <param name="AliasCharacterId">The entry whose later observations are recorded on the kept character.</param>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-identities-linked")]
public record CharacterIdentitiesLinked(CharacterId KeptCharacterId, CharacterId AliasCharacterId);

/// <summary>The player undid a link. Later observations of the alias are recorded on the alias again.</summary>
/// <param name="KeptCharacterId">The entry the alias was linked to.</param>
/// <param name="AliasCharacterId">The entry that is on its own again.</param>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-identities-unlinked")]
public record CharacterIdentitiesUnlinked(CharacterId KeptCharacterId, CharacterId AliasCharacterId);

/// <summary>The player said two entries are not the same character, so the pair is not suggested again.</summary>
/// <param name="EarlierCharacterId">The entry that stopped being observed.</param>
/// <param name="LaterCharacterId">The entry that appeared afterwards.</param>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-link-suggestion-dismissed")]
public record CharacterLinkSuggestionDismissed(CharacterId EarlierCharacterId, CharacterId LaterCharacterId);

/// <summary>Recorded on the alias when it is linked: it leaves the roster and keeps what was observed for it.</summary>
/// <param name="WorkspaceId">The workspace of both entries.</param>
/// <param name="IntoCharacterId">The kept character.</param>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-identity-absorbed")]
public record CharacterIdentityAbsorbed(WorkspaceId WorkspaceId, CharacterId IntoCharacterId);

/// <summary>Recorded on the alias when its link is undone: it is back on the roster.</summary>
/// <param name="WorkspaceId">The workspace of both entries.</param>
/// <param name="FromCharacterId">The character it was linked to.</param>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-identity-released")]
public record CharacterIdentityReleased(WorkspaceId WorkspaceId, CharacterId FromCharacterId);

/// <summary>The player archived a character: hidden from the roster, Today and totals, history kept.</summary>
/// <param name="WorkspaceId">The character's workspace.</param>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-archived")]
public record CharacterArchived(WorkspaceId WorkspaceId);

/// <summary>The player restored an archived character.</summary>
/// <param name="WorkspaceId">The character's workspace.</param>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-restored")]
public record CharacterRestored(WorkspaceId WorkspaceId);
