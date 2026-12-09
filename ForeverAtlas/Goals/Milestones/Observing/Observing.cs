using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Goals.Milestones.Observing;

/// <summary>
/// Records that goals were seen reached while the app was open. A goal's state is composed on read from the last
/// observations and is never stored, so this is the only record of when a reached goal was first seen reached. The
/// time is when the app first noticed, which can be later than when it happened; a goal never noticed has no time.
/// Demo workspaces record nothing.
/// </summary>
[Command]
public record RecordGoalsReached(WorkspaceId WorkspaceId, GoalKind Kind, GoalId[] GoalIds) : ICanProvideEventSourceId
{
    public const int MaximumGoalIds = 250;

    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<GoalReachedObserved>, ValidationResult> Handle(GoalReachedLog? log, WorkspaceContents? workspace, GoalTree? tree, GoldGoalBook? goldGoals)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
        {
            return ValidationResult.Error("Choose an active non-demo workspace.", [nameof(WorkspaceId)]);
        }

        var available = Kind == GoalKind.Account
            ? (tree?.Goals ?? []).Select(goal => goal.Id.Value).ToHashSet()
            : (goldGoals?.Goals ?? []).Select(goal => goal.Id.Value).ToHashSet();
        if (GoalIds.Any(id => !available.Contains(id.Value)))
            return ValidationResult.Error("Goal not found in this workspace.", [nameof(GoalIds)]);

        // Goals already recorded keep their first time; repeating them records nothing.
        var known = (log?.Entries ?? []).Where(entry => entry.Kind == Kind).Select(entry => entry.GoalId).ToHashSet();
        return Result<IEnumerable<GoalReachedObserved>, ValidationResult>.Success(
            [.. GoalIds.Select(id => id.Value).Distinct().Where(id => !known.Contains(id)).Select(id => new GoalReachedObserved(Kind, id))]);
    }
}

public class RecordGoalsReachedValidator : CommandValidator<RecordGoalsReached>
{
    public RecordGoalsReachedValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.Kind).IsInEnum();
        RuleFor(command => command.GoalIds).NotNull().Must(ids => ids is { Length: > 0 and <= RecordGoalsReached.MaximumGoalIds })
            .WithMessage($"Give between 1 and {RecordGoalsReached.MaximumGoalIds} goals.");
        RuleForEach(command => command.GoalIds).NotNull().NotEqual(new GoalId(Guid.Empty));
    }
}

/// <summary>
/// A goal was first seen reached by the app. It is an observation, not the player's mark of completion.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("account-goal-reached-observed")]
public record GoalReachedObserved(GoalKind Kind, Guid GoalId);

/// <summary>
/// When each goal was first seen reached, as the time the app recorded it. Keyed by the workspace's event source.
/// </summary>
public record GoalReachedEntry(GoalKind Kind, Guid GoalId, DateTimeOffset ObservedAt);

[ReadModel]
public record GoalReachedLog(WorkspaceId Id, GoalReachedEntry[] Entries)
{
    public static GoalReachedLog Reduce(GoalReachedObserved observed, GoalReachedLog? current, EventContext context)
    {
        current ??= new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), []);
        return current.Entries.Any(entry => entry.Kind == observed.Kind && entry.GoalId == observed.GoalId)
            ? current
            : current with { Entries = [.. current.Entries, new(observed.Kind, observed.GoalId, context.Occurred)] };
    }

    public static GoalReachedLog? Reduce(WorkspaceDeleted deleted, GoalReachedLog? current) => null;
}
