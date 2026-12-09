using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Identity.Dismissing;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

// The player's identity decisions (ADR 0160, after ADR 0136). The whole section is checked before any of it is
// planned: a file that contradicts itself is refused, and a decision about a character the file does not hold is
// left out and counted, so nothing recorded names a character the new workspace lacks.
public sealed partial record WorkspaceImportPlan
{
    sealed partial class Builder
    {
        readonly HashSet<CharacterId> _archived = [];
        readonly HashSet<CharacterId> _linkedAliases = [];
        readonly HashSet<CharacterId> _linkedKept = [];

        string? AddIdentityDecisions()
        {
            if (export.CharacterIdentityDecisions is not { } decisions) return null;
            var links = decisions.Links ?? [];
            var dismissed = decisions.Dismissed ?? [];
            var archived = decisions.Archived ?? [];
            if (!AreConsistent(links) || !AreConsistent(dismissed) || !AreConsistent(archived))
                return $"The character identity decisions section {Invalid}";

            var scopes = links.Length > 0 ? ReadIdentityScopes() : [];
            var planned = links.Count(link => Restore(link, scopes)) + dismissed.Count(Restore) + archived.Count(Restore);
            var total = links.Length + dismissed.Length + archived.Length;
            if (total > 0) Sections.Add(new(WorkspaceImportSections.CharacterIdentityDecisions, planned, total - planned));
            return null;
        }

        Dictionary<CharacterId, (GameRuleset Ruleset, DateTimeOffset ObservedAt)> ReadIdentityScopes()
        {
            var scopes = seed?.CharacterScopes is { } held
                ? new Dictionary<CharacterId, (GameRuleset Ruleset, DateTimeOffset ObservedAt)>(held)
                : [];
            foreach (var recorded in Events)
            {
                if (recorded.Event is not CharacterObserved observed) continue;
                var id = new CharacterId(Guid.Parse(recorded.EventSourceId.Value));
                // As on the roster, an older observation cannot change the scope, and the first known ruleset sticks.
                if (scopes.TryGetValue(id, out var current) &&
                    (current.Ruleset != GameRuleset.Unknown || observed.ObservedAt < current.ObservedAt)) continue;
                scopes[id] = (observed.Ruleset, observed.ObservedAt);
            }

            return scopes;
        }

        // The live command only links characters of the workspace; two old ids never map to one character.
        bool Restore(IdentityLinkExport link, IReadOnlyDictionary<CharacterId, (GameRuleset Ruleset, DateTimeOffset ObservedAt)> scopes)
        {
            if (Pair(link.KeptCharacterId, link.AliasCharacterId) is not ({ } kept, { } alias)) return LeaveOut();
            if (IsLinkedAway(link.KeptCharacterId) || IsLinkedAway(link.AliasCharacterId)) return NotApplicable();
            // Links are restored before the file's own archive marks, so this only holds what an existing workspace
            // archived: a merge links neither from nor to an archived character (ADR 0191).
            if (_archived.Contains(kept) || _archived.Contains(alias)) return NotApplicable();
            // Older backups may have no ruleset on one or both characters; keep their links when scope is unknown.
            if (scopes.TryGetValue(kept, out var keptScope) && scopes.TryGetValue(alias, out var aliasScope) &&
                keptScope.Ruleset != GameRuleset.Unknown && aliasScope.Ruleset != GameRuleset.Unknown &&
                keptScope.Ruleset != aliasScope.Ruleset) return NotApplicable();

            // The file's ids were checked; the same must hold for the characters they map to here.
            var chains = _linkedAliases.Contains(kept) || _linkedKept.Contains(alias);
            // In a merge the links the workspace holds count too: nothing is linked twice or across one of them.
            if (chains || !_linkedAliases.Add(alias)) return seed is null ? LeaveOut() : NotApplicable();
            _linkedKept.Add(kept);
            Events.Add(Dated(new(workspace, new CharacterIdentitiesLinked(kept, alias)), link.LinkedAt));
            Events.Add(Dated(new(alias, new CharacterIdentityAbsorbed(workspace, kept)), link.LinkedAt));
            return true;
        }

        bool Restore(IdentityDismissalExport dismissal)
        {
            if (Pair(dismissal.EarlierCharacterId, dismissal.LaterCharacterId) is not ({ } earlier, { } later)) return LeaveOut();
            if (IsLinkedAway(dismissal.EarlierCharacterId) || IsLinkedAway(dismissal.LaterCharacterId)) return NotApplicable();
            Events.Add(new(workspace, new CharacterLinkSuggestionDismissed(earlier, later)));
            return true;
        }

        bool Restore(ArchivedCharacterExport mark)
        {
            if (Entered(mark.CharacterId) is not { } character) return LeaveOut();
            // A merge never archives the kept character for a mark on an entry linked into it, nor archives twice (ADR 0191).
            if (IsLinkedAway(mark.CharacterId) || !_archived.Add(character)) return NotApplicable();
            Events.Add(Dated(new(character, new CharacterArchived(workspace)), mark.ArchivedAt));
            return true;
        }

        // Both characters as the new workspace knows them, or nothing when the file does not hold two different ones.
        (CharacterId First, CharacterId Second)? Pair(Guid first, Guid second) =>
            Entered(first) is { } one && Entered(second) is { } other && one != other ? (one, other) : null;

        bool NotApplicable()
        {
            Warn(WorkspaceImportWarnings.IdentityDecisionNotApplicable);
            return false;
        }

        bool LeaveOut()
        {
            Warn(WorkspaceImportWarnings.IdentityDecisionCharacterNotFound);
            return false;
        }

        static EventForEventSourceId Dated(EventForEventSourceId @event, DateTimeOffset? occurred) =>
            occurred is { } at ? At(@event, at) : @event;

        // What the live command refuses, the file may not hold: an entry linked twice, a link to itself, or a chain,
        // where an alias is also the kept side of a link. One step must resolve every identity.
        static bool AreConsistent(IdentityLinkExport[] links)
        {
            if (links.Length > WorkspaceImportLimits.MaxCharacters) return false;
            var aliases = new HashSet<Guid>();
            foreach (var link in links)
            {
                if (link is null || !AreTwo(link.KeptCharacterId, link.AliasCharacterId) || !aliases.Add(link.AliasCharacterId)) return false;
            }

            return !links.Any(link => aliases.Contains(link.KeptCharacterId));
        }

        static bool AreConsistent(IdentityDismissalExport[] dismissed)
        {
            if (dismissed.Length > DismissCharacterLinkSuggestion.MaximumDismissed) return false;
            var seen = new HashSet<(Guid, Guid)>();
            foreach (var pair in dismissed)
            {
                if (pair is null || !AreTwo(pair.EarlierCharacterId, pair.LaterCharacterId)) return false;

                // A pair is dismissed once, whichever way round it is written.
                var ordered = pair.EarlierCharacterId.CompareTo(pair.LaterCharacterId) < 0
                    ? (pair.EarlierCharacterId, pair.LaterCharacterId)
                    : (pair.LaterCharacterId, pair.EarlierCharacterId);
                if (!seen.Add(ordered)) return false;
            }

            return true;
        }

        static bool AreTwo(Guid first, Guid second) => first != Guid.Empty && second != Guid.Empty && first != second;

        static bool AreConsistent(ArchivedCharacterExport[] archived)
        {
            if (archived.Length > WorkspaceImportLimits.MaxCharacters) return false;
            var seen = new HashSet<Guid>();
            return archived.All(mark => mark is not null && mark.CharacterId != Guid.Empty && seen.Add(mark.CharacterId));
        }
    }
}
