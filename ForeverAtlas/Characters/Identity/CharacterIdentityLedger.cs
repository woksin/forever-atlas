using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Identity;

/// <summary>A confirmed link with the time it was confirmed.</summary>
public record ConfirmedIdentityLink(Guid KeptCharacterId, Guid AliasCharacterId, DateTimeOffset LinkedAt);

/// <summary>A pair the player said is not one character.</summary>
public record DismissedIdentityPair(Guid EarlierCharacterId, Guid LaterCharacterId);

/// <summary>
/// The identity decisions of one workspace as the player made them (ADR 0160): confirmed links and dismissed
/// suggestions. Keyed by the workspace; the review screen and the workspace export read it.
/// </summary>
[ReadModel]
public record CharacterIdentityLedger(WorkspaceId Id, ConfirmedIdentityLink[] Links, DismissedIdentityPair[] Dismissed)
{
    public static CharacterIdentityLedger Reduce(CharacterIdentitiesLinked linked, CharacterIdentityLedger? current, EventContext context)
    {
        current ??= Empty(context);
        return current with
        {
            Links = [.. current.Links.Where(link => link.AliasCharacterId != linked.AliasCharacterId.Value),
                new(linked.KeptCharacterId.Value, linked.AliasCharacterId.Value, context.Occurred)]
        };
    }

    public static CharacterIdentityLedger? Reduce(CharacterIdentitiesUnlinked unlinked, CharacterIdentityLedger? current) =>
        current is null ? null : current with { Links = [.. current.Links.Where(link => link.AliasCharacterId != unlinked.AliasCharacterId.Value)] };

    public static CharacterIdentityLedger Reduce(CharacterLinkSuggestionDismissed dismissed, CharacterIdentityLedger? current, EventContext context)
    {
        current ??= Empty(context);
        return current.HasDismissed(dismissed.EarlierCharacterId.Value, dismissed.LaterCharacterId.Value)
            ? current
            : current with { Dismissed = [.. current.Dismissed, new(dismissed.EarlierCharacterId.Value, dismissed.LaterCharacterId.Value)] };
    }

    public static CharacterIdentityLedger? Reduce(WorkspaceDeleted deleted, CharacterIdentityLedger? current) => null;

    /// <summary>Whether the pair was dismissed, in either order.</summary>
    /// <param name="first">One entry.</param>
    /// <param name="second">The other entry.</param>
    /// <returns>True when the player said the two are not one character.</returns>
    public bool HasDismissed(Guid first, Guid second) => Dismissed.Any(pair =>
        (pair.EarlierCharacterId == first && pair.LaterCharacterId == second) ||
        (pair.EarlierCharacterId == second && pair.LaterCharacterId == first));

    static CharacterIdentityLedger Empty(EventContext context) => new(new(Guid.Parse(context.EventSourceId.Value)), [], []);
}
