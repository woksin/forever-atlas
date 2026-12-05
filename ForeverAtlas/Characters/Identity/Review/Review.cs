using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Identity.Review;

/// <summary>One roster entry as the identity review shows it.</summary>
/// <param name="Id">The entry.</param>
/// <param name="Name">Its last observed name.</param>
/// <param name="Class">Its class, when observed.</param>
/// <param name="Race">Its race, when observed.</param>
/// <param name="Level">Its level, when observed.</param>
/// <param name="Faction">Its faction, when observed.</param>
/// <param name="FirstObservedAt">When it was first observed; null when that was not recorded.</param>
/// <param name="LastObservedAt">When it was last observed.</param>
public record IdentityReviewCharacter(
    CharacterId Id, CharacterName Name, string? Class, string? Race, int? Level, string? Faction,
    DateTimeOffset? FirstObservedAt, DateTimeOffset LastObservedAt)
{
    internal static IdentityReviewCharacter From(CharacterDetail character) => new(
        character.Id, character.Name, character.Class, character.Race, character.Level, character.Faction,
        character.FirstObservedAt, character.LastObservedAt);
}

/// <summary>
/// Two entries that may be one character. A suggestion only: nothing is linked until the player confirms it.
/// </summary>
/// <param name="Earlier">The entry that stopped being observed. Confirming keeps this one, with its history.</param>
/// <param name="Later">The entry that appeared afterwards.</param>
/// <param name="NameChanged">Whether the names differ.</param>
/// <param name="FactionChanged">Whether both factions are known and differ.</param>
/// <param name="OtherCandidates">How many other suggestions share one of these two entries. Above zero, the evidence does not single out a pair.</param>
public record CharacterLinkSuggestion(
    IdentityReviewCharacter Earlier, IdentityReviewCharacter Later, bool NameChanged, bool FactionChanged, int OtherCandidates);

/// <summary>A confirmed link.</summary>
/// <param name="Kept">The character on the roster.</param>
/// <param name="Alias">The entry whose later observations are recorded on the kept character.</param>
/// <param name="LinkedAt">When the player confirmed it.</param>
public record ConfirmedCharacterLink(IdentityReviewCharacter Kept, IdentityReviewCharacter Alias, DateTimeOffset LinkedAt);

/// <summary>
/// What the player can review about character identities in a workspace (ADR 0160): suggested links, confirmed
/// links and archived characters. Computed on read; the suggestions are never stored and never acted on.
/// </summary>
/// <param name="Suggestions">Pairs that may be one character, the most recently appeared first.</param>
/// <param name="Links">Confirmed links.</param>
/// <param name="Archived">Archived characters.</param>
[ReadModel]
public record CharacterIdentityReview(CharacterLinkSuggestion[] Suggestions, ConfirmedCharacterLink[] Links, IdentityReviewCharacter[] Archived)
{
    /// <summary>Suggestions shown at once. Past this the roster needs the player's attention more than a longer list.</summary>
    public const int MaximumSuggestions = 50;

    public static ISubject<CharacterIdentityReview> IdentityReviewForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId)
            .CombineLatest(
                rm.Observe<CharacterIdentityLedger>(ledger => ledger.Id == workspaceId),
                (characters, ledgers) => From([.. characters], ledgers.FirstOrDefault()))
            .AsLiveQuery();

    internal static CharacterIdentityReview From(CharacterDetail[] characters, CharacterIdentityLedger? ledger)
    {
        var byId = characters.DistinctBy(character => character.Id).ToDictionary(character => character.Id.Value);
        var links = (ledger?.Links ?? [])
            .Where(link => byId.ContainsKey(link.KeptCharacterId) && byId.ContainsKey(link.AliasCharacterId))
            .OrderByDescending(link => link.LinkedAt)
            .Select(link => new ConfirmedCharacterLink(
                IdentityReviewCharacter.From(byId[link.KeptCharacterId]), IdentityReviewCharacter.From(byId[link.AliasCharacterId]), link.LinkedAt))
            .ToArray();
        var archived = byId.Values.Where(character => character.ArchivedAt is not null)
            .OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase)
            .Select(IdentityReviewCharacter.From).ToArray();
        return new(Suggest([.. byId.Values], ledger), links, archived);
    }

    /// <summary>
    /// Pairs that may be one character after a rename, realm transfer or faction change. Every rule must hold: both on
    /// the roster, neither an alias, and the later one not already kept by a link; the same account; the same known class; the same known race unless the
    /// faction changed; the same region and ruleset where both are known; a level that did not go down; and the earlier
    /// entry last observed before the later one was first observed. Unknown is never taken as a match.
    /// </summary>
    /// <param name="characters">The workspace's characters.</param>
    /// <param name="ledger">The player's identity decisions.</param>
    /// <returns>The suggestions, capped at <see cref="MaximumSuggestions"/>.</returns>
    internal static CharacterLinkSuggestion[] Suggest(CharacterDetail[] characters, CharacterIdentityLedger? ledger)
    {
        // A kept character can take another alias, so it may be the earlier side again after a second rename. It is
        // never the later side: linking a kept character away would make a chain, which the command refuses.
        var kept = (ledger?.Links ?? []).Select(link => link.KeptCharacterId).ToHashSet();
        var open = characters.Where(character => character.RetiredAt is null && character.LinkedInto is null).ToArray();
        var pairs = (
            from earlier in open
            from later in open
            where !kept.Contains(later.Id.Value) && MayBeSame(earlier, later) && ledger?.HasDismissed(earlier.Id.Value, later.Id.Value) is not true
            select (Earlier: earlier, Later: later)).ToArray();
        return [.. pairs
            .OrderByDescending(pair => pair.Later.FirstObservedAt)
            .ThenBy(pair => pair.Earlier.Name.Value, StringComparer.Ordinal)
            .ThenBy(pair => pair.Earlier.Id.Value)
            .Take(MaximumSuggestions)
            .Select(pair => new CharacterLinkSuggestion(
                IdentityReviewCharacter.From(pair.Earlier),
                IdentityReviewCharacter.From(pair.Later),
                !Same(pair.Earlier.Name.Value, pair.Later.Name.Value),
                FactionChanged(pair.Earlier, pair.Later),
                pairs.Count(other => other != pair && (other.Earlier.Id == pair.Earlier.Id || other.Later.Id == pair.Later.Id))))];
    }

    static bool MayBeSame(CharacterDetail earlier, CharacterDetail later) =>
        earlier.Id != later.Id && SameOwner(earlier, later) && SameBuild(earlier, later) && SameGame(earlier, later) && Continues(earlier, later);

    static bool SameOwner(CharacterDetail earlier, CharacterDetail later) =>
        earlier.IsDemo == later.IsDemo && earlier.AccountAlias is not null && earlier.AccountAlias == later.AccountAlias;

    // A faction change changes the race; nothing else does.
    static bool SameBuild(CharacterDetail earlier, CharacterDetail later) =>
        Known(earlier.Class) && Same(earlier.Class, later.Class) &&
        ((Known(earlier.Race) && Same(earlier.Race, later.Race)) || FactionChanged(earlier, later));

    static bool SameGame(CharacterDetail earlier, CharacterDetail later) =>
        (earlier.Region == GameRegion.Unknown || later.Region == GameRegion.Unknown || earlier.Region == later.Region) &&
        (earlier.Ruleset == GameRuleset.Unknown || later.Ruleset == GameRuleset.Unknown || earlier.Ruleset == later.Ruleset);

    // One disappears before the other appears, and the level did not go down.
    static bool Continues(CharacterDetail earlier, CharacterDetail later) =>
        earlier.Level is { } before && later.Level is { } after && after >= before &&
        later.FirstObservedAt is { } appeared && earlier.LastObservedAt < appeared;

    static bool FactionChanged(CharacterDetail earlier, CharacterDetail later) =>
        Known(earlier.Faction) && Known(later.Faction) && !Same(earlier.Faction, later.Faction);

    static bool Known(string? value) => !string.IsNullOrWhiteSpace(value) && !Same(value, "Unknown");

    static bool Same(string? first, string? second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}
