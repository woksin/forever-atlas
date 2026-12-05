using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Reputation.ObservationHistory;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Reputation.SessionRates;

public record ReputationSessionOption(FarmSessionId Id, DateTimeOffset StartedAt, DateTimeOffset EndedAt, long ActiveSeconds);

public record LinkedReputationSession(ReputationSessionOption Session, DateTimeOffset? Before, DateTimeOffset? After, long? NetReputation);

public record ReputationRange(double Low, double High);

public record ReputationGoalSessionRate(
    FactionKey Faction,
    int SampleCount,
    int MinimumSamples,
    ReputationRange? PerHour,
    ReputationRange? HoursToGoal,
    DateTimeOffset? CurrentObservedAt,
    LinkedReputationSession[] LinkedSessions);

/// <summary>Farm-session evidence for the open reputation goals of an active character.</summary>
[ReadModel]
public record ReputationSessionRates(ReputationGoalSessionRate[] Goals, ReputationSessionOption[] AvailableSessions)
{
    const int MaximumAvailableSessions = 50;

    public static ISubject<IEnumerable<ReputationSessionRates>> ReputationSessionRatesForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels rm, TimeProvider clock) =>
        Observable.CombineLatest(
            rm.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId && !workspace.IsDemo && !workspace.IsDeleted),
            rm.Observe<CharacterDetail>(character => character.Id == characterId && character.WorkspaceId == workspaceId && !character.IsDemo && character.RetiredAt == null),
            rm.Observe<ReputationState>(state => state.Id == characterId),
            rm.Observe<ReputationObservationHistory>(history => history.Id == characterId),
            rm.Observe<FarmSession>(session => session.WorkspaceId == workspaceId && session.CharacterId == characterId && !session.IsSample),
            (workspaces, characters, states, histories, sessions) => Compose(
                workspaces.Any() && characters.Any(), states.FirstOrDefault(), histories.FirstOrDefault(), sessions, clock.GetUtcNow()))
            .AsLiveQuery();

    static IEnumerable<ReputationSessionRates> Compose(bool isActive, ReputationState? state, ReputationObservationHistory? history, IEnumerable<FarmSession> sessions, DateTimeOffset now)
    {
        if (!isActive || state is null) return [];

        var all = sessions.OrderByDescending(session => session.StartedAt).ThenBy(session => session.Id.Value).ToArray();
        var finished = all.Where(session => FarmSessionMath.CanLinkToReputationGoal(session) && session.EndedAt <= now).ToArray();
        var goalFactions = state.Goals.Select(goal => goal.Faction).ToHashSet();
        var available = finished.Where(session => session.ReputationGoalFaction is not { } faction || !goalFactions.Contains(faction))
            .Take(MaximumAvailableSessions);
        var evidence = new SessionRateEvidence([.. (history?.Snapshots ?? []).Where(snapshot => snapshot.At <= now)], all);
        return [new(
            [.. state.Goals.Select(goal => evidence.Estimate(goal, state, finished.Where(session => session.ReputationGoalFaction == goal.Faction), now))],
            [.. available.Select(ToOption)])];
    }

    internal static ReputationSessionOption ToOption(FarmSession session) => new(session.Id, session.StartedAt, session.EndedAt!.Value, FarmSessionMath.ActiveSeconds(session)!.Value);
}

internal sealed class SessionRateEvidence(ReputationSnapshot[] snapshots, FarmSession[] allSessions)
{
    const int MinimumSamples = 3;
    static readonly TimeSpan MaximumObservationGap = TimeSpan.FromHours(1);

    internal ReputationGoalSessionRate Estimate(ReputationGoal goal, ReputationState state, IEnumerable<FarmSession> sessions, DateTimeOffset now)
    {
        var spans = ObservedSpans(goal.Faction);
        var linked = sessions.Select(session => Measure(session, goal.Faction, spans)).ToArray();
        var rates = linked.Where(sample => sample.NetReputation.HasValue)
            .Select(sample => sample.NetReputation!.Value * 3600d / sample.Session.ActiveSeconds).ToArray();
        var range = rates.Length >= MinimumSamples ? new ReputationRange(rates.Min(), rates.Max()) : null;
        var currentAt = state.ObservedAt <= now && state.Completeness != SectionCompleteness.Unknown ? state.ObservedAt : null;
        var remaining = currentAt is { } at ? Remaining(at, goal, spans) : null;
        var eta = range is { Low: > 0 } && remaining is > 0 ? new ReputationRange(remaining.Value / range.High, remaining.Value / range.Low) : null;
        return new(goal.Faction, rates.Length, MinimumSamples, range, eta, currentAt, linked);
    }

    LinkedReputationSession Measure(FarmSession session, FactionKey faction, IReadOnlyDictionary<ReputationStanding, int> spans)
    {
        var option = ReputationSessionRates.ToOption(session);
        var before = snapshots.LastOrDefault(snapshot => snapshot.At <= option.StartedAt && option.StartedAt - snapshot.At <= MaximumObservationGap);
        var after = snapshots.FirstOrDefault(snapshot => snapshot.At >= option.EndedAt && snapshot.At - option.EndedAt <= MaximumObservationGap);
        if (before is null || after is null || HasOtherSession(session.Id, before.At, after.At))
            return new(option, before?.At, after?.At, null);

        var gain = NumericStanding(before, faction) is { } start && NumericStanding(after, faction) is { } end
            ? Gain(start, end, spans)
            : null;
        return new(option, before.At, after.At, gain);
    }

    // One observation interval cannot be credited to multiple sessions, linked or not.
    bool HasOtherSession(FarmSessionId id, DateTimeOffset before, DateTimeOffset after) =>
        allSessions.Any(other => other.Id != id && other.StartedAt < after && (other.EndedAt is null || other.EndedAt > before));

    IReadOnlyDictionary<ReputationStanding, int> ObservedSpans(FactionKey faction) => snapshots
        .Select(snapshot => NumericStanding(snapshot, faction)).OfType<ObservedFaction>()
        .GroupBy(row => row.Standing)
        .Where(group => group.Select(row => row.Max).Distinct().Count() == 1)
        .ToDictionary(group => group.Key, group => group.First().Max!.Value);

    long? Remaining(DateTimeOffset at, ReputationGoal goal, IReadOnlyDictionary<ReputationStanding, int> spans) =>
        snapshots.FirstOrDefault(snapshot => snapshot.At == at) is { } snapshot && NumericStanding(snapshot, goal.Faction) is { } start &&
        start.Standing < goal.Target ? ToThreshold(start, goal.Target, spans) : null;

    static ObservedFaction? NumericStanding(ReputationSnapshot snapshot, FactionKey faction)
    {
        var rows = snapshot.Factions.Where(row => row.FactionId == faction.Value).Take(2).ToArray();
        return rows.Length == 1 && rows[0] is { Value: >= 0, Max: > 0 } row &&
            row.Standing >= ReputationStanding.Hated && row.Standing <= ReputationStanding.Exalted && row.Value <= row.Max ? row : null;
    }

    static long? Gain(ObservedFaction start, ObservedFaction end, IReadOnlyDictionary<ReputationStanding, int> spans)
    {
        if (start.Standing == end.Standing) return start.Max == end.Max ? (long?)end.Value - start.Value : null;
        return start.Standing < end.Standing
            ? ToThreshold(start, end.Standing, spans) + end.Value
            : -(ToThreshold(end, start.Standing, spans) + start.Value);
    }

    static long? ToThreshold(ObservedFaction start, ReputationStanding target, IReadOnlyDictionary<ReputationStanding, int> spans)
    {
        var amount = (long)start.Max!.Value - start.Value!.Value;
        for (var rank = start.Standing + 1; rank < target; rank++)
        {
            if (!spans.TryGetValue(rank, out var span)) return null;
            amount += span;
        }
        return amount;
    }
}
