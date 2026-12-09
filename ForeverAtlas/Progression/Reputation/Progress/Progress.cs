using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Reputation.GoalClosing;
using ForeverAtlas.Progression.Reputation.GoalSetting;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Reputation.Progress;

/// <summary>
/// Observed standings and the reputation goals of one character.
/// </summary>
[ReadModel]
public partial record ReputationState(
    CharacterId Id,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedFaction> Factions,
    IEnumerable<ReputationGoal> Goals,
    IEnumerable<ObservedFactionStanding>? Standings = null)
{
    public static ReputationState? Reduce(WorkspaceItemRemoved removed, ReputationState? current) => null;
    public static ReputationState? Reduce(CharacterRemovedWithWorkspace removed, ReputationState? current) => null;

    public static ISubject<IEnumerable<ReputationState>> ReputationStateForCharacter(CharacterId characterId, IReadModels rm) =>
        LinkedObservations.ObserveFor(characterId, rm, ids => rm.Observe<ReputationState>(state => ids.Contains(state.Id)),
            row => row.Id, rows => LinkedObservations.Latest(rows, row => row.ObservedAt) is { } latest ? latest with
            {
                Id = characterId,
                Goals = rows.FirstOrDefault(row => row.Id == characterId)?.Goals ?? []
            } : null).AsLiveQuery();

    public static ReputationState Reduce(ReputationObserved observed, ReputationState? current, EventContext context)
    {
        current ??= Empty(context);
        return SectionMerge.ShouldReplace(current.Completeness, current.ObservedAt, observed.Completeness, observed.ObservedAt)
            ? current with
            {
                Completeness = observed.Completeness,
                ObservedAt = observed.ObservedAt,
                Factions = observed.Completeness == SectionCompleteness.Unknown ? [] : observed.Factions,
                Standings = observed.Completeness == SectionCompleteness.Unknown ? null : observed.Standings
            }
            : current;
    }

    public static ReputationState Reduce(ReputationGoalSet set, ReputationState? current, EventContext context)
    {
        current ??= Empty(context);
        return current with
        {
            Goals = [.. current.Goals.Where(goal => goal.Faction != set.Faction), new ReputationGoal(set.Faction, set.Target, context.Occurred)]
        };
    }

    public static ReputationState Reduce(ReputationGoalClosed closed, ReputationState? current, EventContext context)
    {
        current ??= Empty(context);
        return current with { Goals = [.. current.Goals.Where(goal => goal.Faction != closed.Faction)] };
    }

    static ReputationState Empty(EventContext context) =>
        new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), SectionCompleteness.Unknown, null, [], []);
}

public record ReputationGoal(FactionKey Faction, ReputationStanding Target, DateTimeOffset SetAt);

/// <summary>
/// Standing, goals and repeatable sources for one character. Every number derived from the catalog is an estimate.
/// </summary>
[ReadModel]
public record ReputationProgress(
    CharacterId CharacterId,
    CharacterName Name,
    bool IsDemo,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<FactionProgress> Factions,
    CatalogVersion Catalog,
    IEnumerable<ObservedFactionStanding> Standings)
{
    public static async Task<ReputationProgress?> ReputationForCharacter(CharacterId characterId, IReadModels rm)
    {
        var character = await rm.GetInstanceById<CharacterDetail>(characterId.Value);
        if (character is null)
        {
            return null;
        }

        var state = await rm.GetInstanceById<ReputationState>(characterId.Value);
        var factions = FixtureCatalog.Factions.Select(faction => faction.Key.Value)
            .Concat(state?.Factions.Select(faction => faction.FactionId) ?? [])
            .Concat(state?.Goals.Select(goal => goal.Faction.Value) ?? [])
            .Distinct();
        return new(
            characterId,
            character.Name,
            character.IsDemo,
            state?.Completeness ?? SectionCompleteness.Unknown,
            state?.ObservedAt,
            [.. factions.Select(faction => ReputationEstimates.For(faction, state))],
            FixtureCatalog.Version,
            state?.Standings ?? []);
    }
}

public record FactionProgress(
    FactionKey Faction,
    string Name,
    bool InCatalog,
    bool Observed,
    ReputationStanding Standing,
    int? Value,
    int? Max,
    ReputationStanding? GoalTarget,
    bool GoalReached,
    int? RemainingToGoal,
    string? RemainingUnknownReason,
    IEnumerable<ReputationSourceEstimate> Sources,
    CatalogProvenance? Provenance);

public record ReputationSourceEstimate(
    string Key,
    string Description,
    bool Repeatable,
    EvidenceLabel Evidence,
    int? ReputationPerCompletion,
    bool? Usable,
    int? CompletionsNeeded,
    int? MinutesNeeded,
    string? Note);

public static class ReputationEstimates
{
    public static ReputationStanding StandingOf(ReputationState? state, int faction) =>
        state?.Factions.FirstOrDefault(observed => observed.FactionId == faction)?.Standing ?? ReputationStanding.Unknown;

    internal static FactionProgress For(int faction, ReputationState? state)
    {
        var entry = FixtureCatalog.Faction(faction);
        var observed = state?.Factions.FirstOrDefault(candidate => candidate.FactionId == faction);
        var goal = state?.Goals.FirstOrDefault(candidate => candidate.Faction.Value == faction);
        var standing = observed?.Standing ?? ReputationStanding.Unknown;
        var reached = goal is not null && standing != ReputationStanding.Unknown && standing >= goal.Target;
        var (remaining, reason) = goal is null ? ((int?)null, (string?)null) : Remaining(observed, goal.Target);
        return new(
            faction,
            entry?.Name ?? $"Faction {faction} (not in catalog)",
            entry is not null,
            observed is not null,
            standing,
            observed?.Value,
            observed?.Max,
            goal?.Target,
            reached,
            remaining,
            reason,
            [.. FixtureCatalog.ReputationSources.Where(source => source.Faction.Value == faction).Select(source => Estimate(source, standing, remaining))],
            entry?.Provenance);
    }

    static (int? Remaining, string? Reason) Remaining(ObservedFaction? observed, ReputationStanding target)
    {
        if (observed is null || observed.Standing == ReputationStanding.Unknown)
        {
            return (null, "Standing has not been observed.");
        }

        if (observed.Standing >= target)
        {
            return (0, null);
        }

        if (observed.Value is not { } value || observed.Max is not { } max)
        {
            return (null, "Progress inside the current standing was not observed.");
        }

        var remaining = Math.Max(0, max - value);
        for (var standing = observed.Standing + 1; standing < target; standing++)
        {
            if (!FixtureCatalog.StandingSpans.TryGetValue(standing, out var span))
            {
                return (null, $"The catalog does not know how much reputation {standing} takes.");
            }

            remaining += span;
        }

        return (remaining, null);
    }

    static ReputationSourceEstimate Estimate(ReputationSource source, ReputationStanding standing, int? remaining)
    {
        bool? usable = source.UsableUntil is not { } until ? true : standing == ReputationStanding.Unknown ? null : standing < until;
        var completions = remaining is > 0 && source is { Repeatable: true, ReputationPerCompletion: > 0 } && usable != false
            ? (int?)Math.Ceiling(remaining.Value / (decimal)source.ReputationPerCompletion.Value)
            : null;
        var note = usable switch
        {
            false => $"No longer gives reputation at {standing}.",
            null => "Whether this still gives reputation is unknown until standing is observed.",
            _ when source.ReputationPerCompletion is null => "Reputation per completion is unknown.",
            _ when source.MinutesPerCompletion is null => "Time per completion is unknown, so no time estimate is given.",
            _ when source.UsableUntil is not null => $"Stops giving reputation at {source.UsableUntil}; the estimate ignores that cut-off.",
            _ => null
        };
        return new(source.Key, source.Description, source.Repeatable, source.Evidence, source.ReputationPerCompletion, usable, completions,
            completions is not null && source.MinutesPerCompletion is { } minutes ? completions * minutes : null, note);
    }
}
