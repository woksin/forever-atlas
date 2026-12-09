using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Detail;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

/// <summary>A confirmed identity link, by the old workspace's character ids.</summary>
/// <param name="KeptCharacterId">The character on the roster.</param>
/// <param name="AliasCharacterId">The entry whose later observations are recorded on the kept character.</param>
/// <param name="LinkedAt">When the player confirmed it.</param>
public record IdentityLinkExport(Guid KeptCharacterId, Guid AliasCharacterId, DateTimeOffset? LinkedAt);

/// <summary>A pair the player said is not one character.</summary>
/// <param name="EarlierCharacterId">The entry that stopped being observed.</param>
/// <param name="LaterCharacterId">The entry that appeared afterwards.</param>
public record IdentityDismissalExport(Guid EarlierCharacterId, Guid LaterCharacterId);

/// <summary>An archived character.</summary>
/// <param name="CharacterId">The character.</param>
/// <param name="ArchivedAt">When the player archived it.</param>
public record ArchivedCharacterExport(Guid CharacterId, DateTimeOffset? ArchivedAt);

/// <summary>
/// The player's identity decisions (ADR 0160). Only decisions about characters that are in the file are written, so
/// the file names no character it does not hold. Each list is absent when empty.
/// </summary>
/// <param name="Links">Confirmed links.</param>
/// <param name="Dismissed">Dismissed suggestions.</param>
/// <param name="Archived">Archived characters.</param>
public record CharacterIdentityDecisionsExport(IdentityLinkExport[]? Links, IdentityDismissalExport[]? Dismissed, ArchivedCharacterExport[]? Archived)
{
    internal static CharacterIdentityDecisionsExport? From(IReadOnlyCollection<CharacterDetail> characters, CharacterIdentityLedger? ledger)
    {
        var exported = characters.Select(character => character.Id.Value).ToHashSet();
        var links = (ledger?.Links ?? [])
            .Where(link => exported.Contains(link.KeptCharacterId) && exported.Contains(link.AliasCharacterId))
            .OrderBy(link => link.AliasCharacterId)
            .Select(link => new IdentityLinkExport(link.KeptCharacterId, link.AliasCharacterId, link.LinkedAt)).ToArray();
        var dismissed = (ledger?.Dismissed ?? [])
            .Where(pair => exported.Contains(pair.EarlierCharacterId) && exported.Contains(pair.LaterCharacterId))
            .OrderBy(pair => pair.EarlierCharacterId).ThenBy(pair => pair.LaterCharacterId)
            .Select(pair => new IdentityDismissalExport(pair.EarlierCharacterId, pair.LaterCharacterId)).ToArray();
        var archived = characters.Where(character => character.ArchivedAt is not null).OrderBy(character => character.Id.Value)
            .Select(character => new ArchivedCharacterExport(character.Id.Value, character.ArchivedAt)).ToArray();
        return links.Length + dismissed.Length + archived.Length == 0
            ? null
            : new(links.Length == 0 ? null : links, dismissed.Length == 0 ? null : dismissed, archived.Length == 0 ? null : archived);
    }
}
