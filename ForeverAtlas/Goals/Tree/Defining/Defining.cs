using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Goals.Tree.Defining;

/// <summary>
/// Defines a goal in the workspace's goal tree: a name, what it is measured against, the characters it is for,
/// an optional deadline, an optional parent and the goals it waits on. Every value is the player's own statement.
/// </summary>
[Command]
public record DefineAccountGoal(
    WorkspaceId WorkspaceId,
    AccountGoalId GoalId,
    AccountGoalName Name,
    GoalTarget Target,
    IEnumerable<CharacterId>? Owners,
    DateTimeOffset? Deadline,
    AccountGoalId? ParentId,
    IEnumerable<AccountGoalId>? DependsOn) : ICanProvideEventSourceId
{
    // Goals are facts of the workspace; the goal tree reducer keys on the workspace's event source.
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<AccountGoalDefined, ValidationResult>> Handle(GoalTree? tree, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var decision = DecideDefinition(tree);
        if (!decision.TryGetResult(out var defined)) return decision;
        if (await GoalOwnerRoster.Validate(WorkspaceId, defined.Owners, pipeline, cancellationToken) is { } rosterProblem) return rosterProblem;
        return decision;
    }

    // Import checks owners against the new roster it is about to create, not the existing directory.
    internal Result<AccountGoalDefined, ValidationResult> DecideDefinition(GoalTree? tree)
    {
        if (tree is { IsDeleted: true }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (tree?.Find(GoalId) is not null) return ValidationResult.Error("That goal already exists.", [nameof(GoalId)]);
        if ((tree?.Goals.Length ?? 0) >= GoalTree.MaximumGoals) return ValidationResult.Error("Archive a goal before adding more.", [nameof(GoalId)]);
        CharacterId[] owners = [.. (Owners ?? []).Where(owner => owner is not null && owner != CharacterId.NotSet).Distinct()];

        var parent = ParentId is null || ParentId == AccountGoalId.NotSet ? null : ParentId;
        AccountGoalId[] dependsOn = [.. DependsOn ?? []];
        var links = tree ?? new GoalTree(WorkspaceId, [], false);
        if (links.LinkProblem(GoalId, parent, dependsOn) is { } linkProblem) return ValidationResult.Error(linkProblem, [nameof(ParentId)]);

        return new AccountGoalDefined(GoalId, Name.Value.Trim(), Target.Normalized(), owners, Deadline, parent, dependsOn);
    }
}

public class DefineAccountGoalValidator : CommandValidator<DefineAccountGoal>
{
    public DefineAccountGoalValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.GoalId).NotNull().NotEqual(AccountGoalId.NotSet);
        RuleFor(command => command.Name == null ? null : command.Name.Value)
            .NotEmpty().MaximumLength(GoalTree.MaximumNameLength)
            .OverridePropertyName(nameof(DefineAccountGoal.Name));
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
/// A goal was defined in the workspace's goal tree. The target, owners, deadline and links are the player's
/// statements; an empty owner list means the goal is for the whole workspace. Nothing here is an observation.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("account-goal-defined")]
public record AccountGoalDefined(
    AccountGoalId GoalId,
    string Name,
    GoalTarget Target,
    CharacterId[] Owners,
    DateTimeOffset? Deadline,
    AccountGoalId? ParentId,
    AccountGoalId[] DependsOn);
