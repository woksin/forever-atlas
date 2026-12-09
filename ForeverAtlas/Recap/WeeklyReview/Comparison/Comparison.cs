using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Attendance;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.WeekPlan;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Goals.Milestones;
using ForeverAtlas.Goals.Milestones.Listing;
using ForeverAtlas.Today.Actions.Listing;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Today.Sessions.LinkingFarmSession;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Recap.WeeklyReview.Comparison;

public enum WeeklyActivityKind { Reminder, TodayAction, FarmSession, RaidEntry, RaidLockoutSeen, GoalMarked, GoalReached }

public enum WeekBlockOutcome { Hit, NoRecordedMatch, NotYet, Unmatchable }

public record WeeklyActivity(WeeklyActivityKind Kind, DateTimeOffset At, CharacterId? CharacterId = null, string? Label = null);

public record WeekBlockResult(WeekBlock Block, WeekBlockOutcome Outcome, WeeklyActivity? Evidence = null, bool CanCarryOver = false);

/// <summary>Recorded activity versus placed intentions, without using plan titles as evidence.</summary>
[ReadModel]
public record WeeklyComparison(WeekBlockResult[] Blocks, WeeklyActivity[] Activities, bool Available = true)
{
    public static ISubject<WeeklyComparison> WeeklyComparisonInWorkspace(WorkspaceId workspaceId, ReviewWeekStart weekStart, string timeZoneId,
        IReadModels models, TimeProvider clock)
    {
        if (weekStart is not { Value: var startDate } || !Reflection.WeeklyReflection.IsWeekStart(startDate) ||
            string.IsNullOrWhiteSpace(timeZoneId) ||
            !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
            return new BehaviorSubject<WeeklyComparison>(new([], [], false));

        var start = DateOnly.ParseExact(startDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var end = start.AddDays(6);
        var weekEnd = end.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return Observable.CombineLatest(
            models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted),
            WeekBlock.WeekBlocksInWorkspace(workspaceId, models),
            models.Observe<Reminder>(row => row.WorkspaceId == workspaceId),
            ActivityState.ActivityStatesInWorkspace(workspaceId, models),
            models.Observe<SavedRecommendation>(row => row.WorkspaceId == workspaceId),
            models.Observe<SavedFarmSessionLink>(row => row.WorkspaceId == workspaceId),
            models.Observe<FarmSession>(row => row.WorkspaceId == workspaceId && !row.IsSample && row.State == FarmSessionState.Ended && row.EndedAt != null),
            models.Observe<RaidAttendanceEvidence>(row => row.WorkspaceId == workspaceId),
            GoalMilestone.GoalMilestonesInWorkspace(workspaceId, models),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (workspaces, blocks, reminders, actions, recommendations, links, sessions, attendance, goals, _) =>
            {
                if (!workspaces.Any()) return new WeeklyComparison([], [], false);
                var now = clock.GetUtcNow();
                DateOnly Day(DateTimeOffset at) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime);
                bool InWeek(DateTimeOffset? at)
                {
                    if (at is not { } value || value > now) return false;
                    var found = Day(value);
                    return found >= start && found <= end;
                }

                var week = new WeekEvidence(InWeek, reminders, actions, recommendations, links, sessions, RaidActivities(attendance, InWeek), goals);
                var planned = blocks.Where(block => string.CompareOrdinal(block.Day, startDate) >= 0 &&
                        string.CompareOrdinal(block.Day, weekEnd) <= 0)
                    .OrderBy(block => block.Day, StringComparer.Ordinal).ThenBy(block => block.StartMinute).ThenBy(block => block.Id.Value);
                return new WeeklyComparison([.. week.Compare(planned, Day(now) > end)], week.Activities());
            }).AsLiveQuery();
    }

    static IEnumerable<WeeklyActivity> RaidActivities(IEnumerable<RaidAttendanceEvidence> attendance, Func<DateTimeOffset?, bool> inWeek) =>
        attendance.SelectMany(row => row.Captures.Where(capture => capture.Raid is not null && inWeek(capture.At)).Select(capture => (Character: row.Id, Capture: capture)))
            .GroupBy(row => (row.Character, row.Capture.EntryRecordId, row.Capture.Raid))
            .Select(group => group.MinBy(row => row.Capture.At))
            .Select(row => new WeeklyActivity(row.Capture.EntryRecordId is null ? WeeklyActivityKind.RaidLockoutSeen : WeeklyActivityKind.RaidEntry,
                row.Capture.At, row.Character, row.Capture.Raid?.Name));
}

internal sealed class WeekEvidence(Func<DateTimeOffset?, bool> inWeek, IEnumerable<Reminder> reminders,
    IEnumerable<ActivityState> actions, IEnumerable<SavedRecommendation> recommendations, IEnumerable<SavedFarmSessionLink> links,
    IEnumerable<FarmSession> sessions, IEnumerable<WeeklyActivity> raids, IEnumerable<GoalMilestone> goals)
{
    readonly Dictionary<string, ActivityState> _actions = actions.Where(row => inWeek(row.CompletedAt)).ToDictionary(row => row.ActivityKey?.Value ?? string.Empty, StringComparer.Ordinal);
    readonly Dictionary<Guid, SavedRecommendation> _recommendations = recommendations.ToDictionary(row => row.Id.Value);
    readonly Dictionary<Guid, SavedFarmSessionLink> _links = links.ToDictionary(row => row.Id.Value);
    readonly Dictionary<Guid, FarmSession> _sessions = sessions.Where(row => inWeek(row.EndedAt)).ToDictionary(row => row.Id.Value);
    readonly GoalMilestone[] _goals = [.. goals];
    readonly HashSet<(string Source, Guid Id)> _claimed = [];

    internal IEnumerable<WeekBlockResult> Compare(IEnumerable<WeekBlock> blocks, bool closed) => blocks.Select(block => Compare(block, closed));

    WeekBlockResult Compare(WeekBlock block, bool closed)
    {
        if (block.SourceId is not { } id) return new(block, WeekBlockOutcome.Unmatchable);

        return block.Source switch
        {
            WeekBlockRules.TodayPlan when _recommendations.TryGetValue(id, out var recommendation) && recommendation.CharacterId == block.CharacterId =>
                Resolve(block, id, ForRecommendation(recommendation), closed, canCarry: true),
            WeekBlockRules.GoalSchedule when _goals.FirstOrDefault(goal => goal.Kind == GoalKind.Account && goal.GoalId == id) is { } goal =>
                Resolve(block, id, ForGoal(goal), closed, canCarry: goal.MarkedDoneAt is null && goal.ReachedObservedAt is null),
            _ => new(block, WeekBlockOutcome.Unmatchable)
        };
    }

    WeekBlockResult Resolve(WeekBlock block, Guid id, ((string, Guid) Key, WeeklyActivity Activity)? proof, bool closed, bool canCarry)
    {
        var source = (block.Source, id);
        if (!_claimed.Contains(source) && proof is { } match && _claimed.Add(match.Key))
        {
            _claimed.Add(source);
            return new(block, WeekBlockOutcome.Hit, match.Activity);
        }

        return new(block, closed ? WeekBlockOutcome.NoRecordedMatch : WeekBlockOutcome.NotYet,
            CanCarryOver: closed && canCarry && proof is null);
    }

    ((string, Guid) Key, WeeklyActivity Activity)? ForRecommendation(SavedRecommendation recommendation)
    {
        if (LinkedSession(recommendation) is { } session)
            return (("farm-session", session.Id.Value), Farm(session));

        return _actions.TryGetValue(recommendation.ActivityKey?.Value ?? string.Empty, out var action) && action.CompletedOccurrence?.Value == recommendation.Occurrence
            ? (("today-action", action.Id.Value), Today(action, recommendation.CharacterId)) : null;
    }

    FarmSession? LinkedSession(SavedRecommendation recommendation)
    {
        if (!_links.TryGetValue(recommendation.Id.Value, out var link) || !_sessions.TryGetValue(link.FarmSessionId.Value, out var session)) return null;
        return recommendation.CharacterId is null || session.CharacterId == recommendation.CharacterId ? session : null;
    }

    ((string, Guid) Key, WeeklyActivity Activity)? ForGoal(GoalMilestone goal) => GoalActivities(goal).FirstOrDefault() is { } milestone
        ? ((WeekBlockRules.GoalSchedule, goal.GoalId), milestone) : null;

    internal WeeklyActivity[] Activities() =>
    [
        .. reminders.Where(row => inWeek(row.CompletedAt)).Select(row => new WeeklyActivity(WeeklyActivityKind.Reminder, row.CompletedAt!.Value, row.CharacterId, row.Text))
            .Concat(_actions.Values.Select(row => Today(row)))
            .Concat(_sessions.Values.Select(Farm))
            .Concat(raids)
            .Concat(_goals.SelectMany(GoalActivities))
            .OrderByDescending(row => row.At).ThenBy(row => row.Kind)
    ];

    IEnumerable<WeeklyActivity> GoalActivities(GoalMilestone goal)
    {
        if (inWeek(goal.MarkedDoneAt)) yield return new(WeeklyActivityKind.GoalMarked, goal.MarkedDoneAt!.Value, Label: goal.Name);
        if (inWeek(goal.ReachedObservedAt)) yield return new(WeeklyActivityKind.GoalReached, goal.ReachedObservedAt!.Value, Label: goal.Name);
    }

    static WeeklyActivity Today(ActivityState action, CharacterId? character = null) =>
        new(WeeklyActivityKind.TodayAction, action.CompletedAt!.Value, character);

    static WeeklyActivity Farm(FarmSession session) => new(WeeklyActivityKind.FarmSession, session.EndedAt!.Value, session.CharacterId);
}
