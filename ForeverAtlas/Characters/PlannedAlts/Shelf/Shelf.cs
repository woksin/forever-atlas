using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using CharacterRosterIntent = ForeverAtlas.Characters.RosterPlan.RosterPlan;

namespace ForeverAtlas.Characters.PlannedAlts.Shelf;

public record PlannedAltMatch(CharacterId Id, CharacterName Name);

[ReadModel]
public record PlannedAlt(PlannedAltId Id, PlannedAltIntent Intent, CharacterId? CharacterId, CharacterName? CharacterName, PlannedAltMatch[] SuggestedMatches,
    bool IsLinkStale = false)
{
    [NotAnExport("Reads planned alts and their suggested matches in one active workspace.")]
    public static ISubject<IEnumerable<PlannedAlt>> PlannedAltsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        Observable.CombineLatest(
            models.Observe<PlannedAltBook>(book => book.Id == workspaceId),
            models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId && !workspace.IsDeleted),
            models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null),
            (books, workspaces, roster) => workspaces.FirstOrDefault() is { } workspace && books.FirstOrDefault() is { } book
                ? PlannedAltMatches.Compose(book.Entries, roster, workspace)
                : []).AsLiveQuery();
}

internal static class PlannedAltMatches
{
    internal static IEnumerable<PlannedAlt> Compose(PlannedAltEntry[] plans, IEnumerable<CharacterDetail> roster, WorkspaceContents workspace)
    {
        var characters = roster.Where(character => CharacterRosterIntent.CanEdit(workspace.Id, character.Id, character, workspace))
            .ToDictionary(character => character.Id);
        var linked = plans.Select(plan => plan.CharacterId).OfType<CharacterId>().ToHashSet();
        var available = characters.Values.Where(character => !linked.Contains(character.Id)).ToArray();
        return plans.Select(plan =>
        {
            var character = plan.CharacterId is { } id ? characters.GetValueOrDefault(id) : null;
            return new PlannedAlt(plan.Id, plan.Intent, plan.CharacterId, character?.Name,
                plan.CharacterId is null ? Suggestions(plan.Intent, available) : [], plan.CharacterId is not null && character is null);
        });
    }

    static PlannedAltMatch[] Suggestions(PlannedAltIntent intent, CharacterDetail[] available) =>
        [.. available.Where(character => Known(character.Class) is { } knownClass && Same(knownClass, intent.Class.Value) &&
                MatchesWhenKnown(Known(character.Faction), intent.Faction.Value) &&
                MatchesWhenKnown(Known(character.ClientBuild?.NormalizedRealm) ?? Known(character.ClientBuild?.Realm), intent.Realm.Value))
            .OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase)
            .Select(character => new PlannedAltMatch(character.Id, character.Name))];

    static bool MatchesWhenKnown(string? observed, string intended) => observed is null || Same(observed, intended);

    static bool Same(string observed, string intended) =>
        string.Equals(WithoutSpaces(observed), WithoutSpaces(intended), StringComparison.OrdinalIgnoreCase);

    static string WithoutSpaces(string value) => new([.. value.Where(c => !char.IsWhiteSpace(c))]);

    static string? Known(string? value) => string.IsNullOrWhiteSpace(value) || value.Trim().Equals("Unknown", StringComparison.OrdinalIgnoreCase) ? null : value;
}
