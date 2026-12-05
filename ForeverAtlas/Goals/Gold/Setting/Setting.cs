using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Goals.Gold.Setting;

/// <summary>
/// Sets or revises a gold goal: an amount of observed gold to reach, for the whole workspace or one character,
/// with an optional deadline and an optional daily play time. Every value is the player's own choice.
/// Setting a goal with an identity that already exists revises it.
/// </summary>
[Command]
public record SetGoldGoal(
    WorkspaceId WorkspaceId,
    GoldGoalId GoalId,
    string Name,
    long TargetCopper,
    CharacterId? CharacterId,
    DateTimeOffset? Deadline,
    int PaceWindowDays,
    int? DailyMinutes) : ICanProvideEventSourceId
{
    // Goals are facts of the workspace; the goal book reducer keys on the workspace's event source.
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<GoldGoalSet, ValidationResult> Handle(GoldGoalBook? book, WorkspaceContents? workspace) =>
        Character is null || WorkspaceContents.OwnsCharacter(workspace, Character)
            ? Decide(book)
            : ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterId)]);

    internal Result<GoldGoalSet, ValidationResult> Decide(GoldGoalBook? book)
    {
        if (book is { IsDeleted: true }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (book?.Find(GoalId) is null && (book?.Goals.Length ?? 0) >= GoldGoalBook.MaximumGoals)
        {
            return ValidationResult.Error("Close a gold goal before adding more.", [nameof(GoalId)]);
        }

        return new GoldGoalSet(GoalId, Name.Trim(), TargetCopper, Character, Deadline, PaceWindowDays, DailyMinutes);
    }

    CharacterId? Character => CharacterId == Accounts.Import.CharacterId.NotSet ? null : CharacterId;
}

public class SetGoldGoalValidator : CommandValidator<SetGoldGoal>
{
    public SetGoldGoalValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.GoalId).NotNull().NotEqual(GoldGoalId.NotSet);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(GoldGoalBook.MaximumNameLength);
        RuleFor(command => command.TargetCopper).InclusiveBetween(1, GoldGoalBook.MaximumTargetCopper);
        RuleFor(command => command.PaceWindowDays).InclusiveBetween(GoldGoalBook.MinimumPaceWindowDays, GoldGoalBook.MaximumPaceWindowDays);
        RuleFor(command => command.DailyMinutes).Must(minutes => minutes is null or (>= 1 and <= 1440)).WithMessage("Daily play time is 1 to 1440 minutes, or empty.");
    }
}

/// <summary>
/// A gold goal was set or revised. The target, scope, deadline, pace window and daily play time are the player's
/// statements. A null character means the goal counts the observed gold of every character in the workspace.
/// </summary>
[EventType("gold-goal-set")]
public record GoldGoalSet(
    GoldGoalId GoalId,
    string Name,
    long TargetCopper,
    CharacterId? CharacterId,
    DateTimeOffset? Deadline,
    int PaceWindowDays,
    int? DailyMinutes);
