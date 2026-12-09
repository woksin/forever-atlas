using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Gold;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Goals.Tree.Editing;

/// <summary>
/// Replaces the measure, owners and optional deadline without redefining the goal or changing its links.
/// </summary>
[Command]
public record EditAccountGoal(
    WorkspaceId WorkspaceId,
    AccountGoalId GoalId,
    GoalTarget Target,
    IEnumerable<CharacterId>? Owners,
    DateTimeOffset? Deadline,
    bool KeepDeadline = false) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Task<Result<IEnumerable<AccountGoalEdited>, ValidationResult>> Handle(
        GoalTree? tree, GoldGoalBook? goldGoals, CollectionGoalBook? collections, ICommandPipeline pipeline, CancellationToken cancellationToken) =>
        DecideEdit(tree, goldGoals, collections, pipeline, cancellationToken);

    // Also plans bulk owner edits; the caller decides whether and how to append the facts.
    internal async Task<Result<IEnumerable<AccountGoalEdited>, ValidationResult>> DecideEdit(
        GoalTree? tree, GoldGoalBook? goldGoals, CollectionGoalBook? collections, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (tree is not { IsDeleted: false } || tree.Find(GoalId) is not { } goal)
            return ValidationResult.Error("Choose a goal in this workspace.", [nameof(GoalId)]);
        var target = Target.Normalized();
        if (target != goal.Target && !HasLinkedTarget(target, goldGoals, collections))
            return ValidationResult.Error("Choose a target in this workspace.", [nameof(Target)]);

        var owners = NormalizeOwners(Owners);
        if (await ValidateOwners(owners, pipeline, cancellationToken) is { } ownerProblem) return ownerProblem;

        return Changes(goal, target, owners);
    }

    Result<IEnumerable<AccountGoalEdited>, ValidationResult> Changes(AccountGoal goal, GoalTarget target, CharacterId[] owners)
    {
        var deadline = KeepDeadline ? goal.Deadline : Deadline;
        var sameOwners = owners.Length == goal.Owners.Length && !owners.Except(goal.Owners).Any();
        if (sameOwners && target == goal.Target && deadline == goal.Deadline)
            return Result<IEnumerable<AccountGoalEdited>, ValidationResult>.Success([]);

        return Result<IEnumerable<AccountGoalEdited>, ValidationResult>.Success(
            [new(GoalId, target, sameOwners ? goal.Owners : owners, deadline)]);
    }

    static CharacterId[] NormalizeOwners(IEnumerable<CharacterId>? owners) =>
        [.. (owners ?? []).Where(owner => owner is not null && owner != CharacterId.NotSet).Distinct()];

    async Task<ValidationResult?> ValidateOwners(CharacterId[] owners, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (owners.Length > GoalTree.MaximumOwners) return ValidationResult.Error($"A goal has at most {GoalTree.MaximumOwners} owner characters.", [nameof(Owners)]);
        if (Target.NeedsOwner && owners.Length == 0) return ValidationResult.Error("Choose the character this goal is for.", [nameof(Owners)]);
        return await GoalOwnerRoster.Validate(WorkspaceId, owners, pipeline, cancellationToken);
    }

    internal static bool HasLinkedTarget(GoalTarget target, GoldGoalBook? goldGoals, CollectionGoalBook? collections) => target switch
    {
        { Measure: GoalMeasure.Gold, GoldGoalId: { } id } => goldGoals?.Find(new GoldGoalId(id)) is not null,
        { Measure: GoalMeasure.Collection, CollectionKind: { } kind, CollectibleId: { } id } => collections?.Find(kind, id) is not null,
        _ => true
    };
}

public class EditAccountGoalValidator : CommandValidator<EditAccountGoal>
{
    public EditAccountGoalValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.GoalId).NotNull().NotEqual(AccountGoalId.NotSet);
        RuleFor(command => command.Target).Cascade(CascadeMode.Stop).NotNull().Custom((target, context) =>
        {
            if (target.Problem() is { } problem) context.AddFailure(problem);
        });
        RuleFor(command => command.Owners).Custom((owners, context) =>
        {
            var command = context.InstanceToValidate;
            if (command.Target is null || command.Target.Problem() is not null) return;
            var count = (owners ?? []).Where(owner => owner is not null && owner != CharacterId.NotSet).Distinct().Count();
            if (count > GoalTree.MaximumOwners) context.AddFailure($"A goal has at most {GoalTree.MaximumOwners} owner characters.");
            else if (command.Target.NeedsOwner && count == 0) context.AddFailure("Choose the character this goal is for.");
        });
    }
}

/// <summary>
/// The new authored details of an existing goal. Empty owners mean the whole workspace; null clears the deadline.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("account-goal-edited")]
public record AccountGoalEdited(AccountGoalId GoalId, GoalTarget Target, CharacterId[] Owners, DateTimeOffset? Deadline);

/// <summary>
/// An edit was undone (ADR 0179): the earlier measure and owners are back, with the edit time they had before.
/// The deadline is never part of this event, so the deadline revision and the alert keys built on it stay put.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("account-goal-edit-undone")]
public record AccountGoalEditUndone(AccountGoalId GoalId, GoalTarget Target, CharacterId[] Owners, DateTimeOffset? LastEditedAt);
