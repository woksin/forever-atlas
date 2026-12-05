using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Gold.Distribution;

public record DistributionGoalNeed(GoldGoalId Id, string Name, long TargetCopper, long? RemainingCopper)
{
    internal DateTimeOffset SetAt { get; init; }
}

public record CharacterGoldDistribution(
    CharacterId Id,
    CharacterName Name,
    CharacterRole[] Roles,
    bool IsDemo,
    bool HasKnownRealm,
    long? ObservedCopper,
    DateTimeOffset? ObservedAt,
    SectionCompleteness Completeness,
    long? ReserveCopper,
    long? DifferenceCopper,
    DistributionGoalNeed[] GoalNeeds);

public record SuggestedGoldTransfer(CharacterId From, CharacterId To, long Copper);

/// <summary>Observed gold versus player-entered reserves. Suggestions are derived on read, never executed or recorded.</summary>
[ReadModel]
public record GoldDistributionOverview(
    WorkspaceId WorkspaceId,
    CharacterGoldDistribution[] Characters,
    SuggestedGoldTransfer[] Suggestions)
{
    public static ISubject<IEnumerable<GoldDistributionOverview>> GoldDistributionInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
                rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.RetiredAt == null),
                rm.Observe<GoldGoalBook>(book => book.Id == workspaceId && !book.IsDeleted),
                (characters, books) => (IEnumerable<GoldDistributionOverview>)[Evaluate(workspaceId, characters, books.FirstOrDefault())])
            .AsLiveQuery();

    static GoldDistributionOverview Evaluate(WorkspaceId workspaceId, IEnumerable<CharacterDetail> characters, GoldGoalBook? goals)
    {
        var needs = (goals?.Goals ?? []).Where(goal => goal.CharacterId is not null).ToLookup(goal => goal.CharacterId);
        var rows = characters.OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase).ThenBy(character => character.Id.Value)
            .Select(character =>
            {
                var context = TransferContext(character);
                return (Context: context, Row: Compare(character, needs[character.Id], context.Realm is not null));
            }).ToArray();
        // Missing realm evidence is not evidence that two characters share a realm.
        var pools = rows.Where(entry => CanSuggestTransfer(entry.Context))
            .GroupBy(entry => entry.Context, entry => entry.Row);
        return new(workspaceId, [.. rows.Select(entry => entry.Row)], [.. pools.SelectMany(Allocate)]);
    }

    static CharacterGoldDistribution Compare(CharacterDetail character, IEnumerable<GoldGoal> goals, bool hasKnownRealm)
    {
        var gold = character.Currency;
        var observed = gold is { Completeness: not SectionCompleteness.Unknown, Copper.Value: >= 0 } ? gold.Copper.Value : (long?)null;
        var comparable = gold is { Completeness: SectionCompleteness.Complete, ObservedAt: not null } ? observed : null;
        return new(character.Id, character.Name, character.Roles ?? [], character.IsDemo, hasKnownRealm, observed, gold?.ObservedAt,
            gold?.Completeness ?? SectionCompleteness.Unknown, character.GoldReserveCopper, comparable - character.GoldReserveCopper,
            [.. goals.Select(goal => new DistributionGoalNeed(goal.Id, goal.Name, goal.TargetCopper,
                comparable is { } balance ? Math.Max(0, goal.TargetCopper - balance) : null) { SetAt = goal.SetAt })]);
    }

    record TransferGroup(bool IsDemo, GameRegion Region, string? Ruleset, string? Faction, string? Realm);

    static bool CanSuggestTransfer(TransferGroup group) =>
        group.Realm is not null && group.Faction is "Alliance" or "Horde" &&
        group.Region != GameRegion.Unknown && !string.IsNullOrWhiteSpace(group.Region?.Value);

    static TransferGroup TransferContext(CharacterDetail character)
    {
        var ruleset = character.Ruleset == GameRuleset.Unknown ? null : Normalize(character.Ruleset?.Value);
        return new(character.IsDemo, character.Region, ruleset, character.Faction, KnownRealm(character.ClientBuild));
    }

    static string? KnownRealm(ExportedClientBuild? build) => build is null or { Completeness: SectionCompleteness.Unknown }
        ? null : RealmLabel(build.NormalizedRealm) ?? RealmLabel(build.Realm);

    static string? RealmLabel(string? value) => Normalize(value) is { } realm && realm != "UNKNOWN" ? realm : null;

    static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    static IEnumerable<SuggestedGoldTransfer> Allocate(IEnumerable<CharacterGoldDistribution> pool)
    {
        var candidates = pool.ToArray();
        var donors = new Queue<(CharacterId Id, long Spare)>(candidates.Where(row => row.DifferenceCopper > 0)
            .OrderByDescending(row => row.Roles.Contains(CharacterRole.Banker)).ThenByDescending(row => row.DifferenceCopper)
            .Select(row => (row.Id, row.DifferenceCopper!.Value)));
        var recipients = candidates.Where(row => row.DifferenceCopper < 0)
            .OrderByDescending(row => row.Roles.Contains(CharacterRole.Crafter)).ThenBy(row => row.DifferenceCopper);

        (CharacterId Id, long Spare) donor = default;
        foreach (var recipient in recipients)
        {
            var shortfall = -recipient.DifferenceCopper!.Value;
            while (shortfall > 0)
            {
                if (donor.Spare == 0 && !donors.TryDequeue(out donor)) yield break;
                var amount = Math.Min(donor.Spare, shortfall);
                yield return new(donor.Id, recipient.Id, amount);
                donor.Spare -= amount;
                shortfall -= amount;
            }
        }
    }
}
