using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree.Archiving;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Editing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.UndoingGroup;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Goals.Tree.BulkEditing;

/// <summary>What one bulk edit does to every selected goal.</summary>
public enum GoalBulkEditAction
{
    Owners = 1,
    Done = 2,
    Archive = 3
}

/// <summary>
/// Changes the owners of, marks done or archives the selected goals as one undoable action. Every row is decided
/// first; the goal facts are then appended together, followed by the marker that makes them one group.
/// </summary>
[Command]
public record ApplyGoalBulkEdit(
    WorkspaceId WorkspaceId,
    GoalBulkEditAction Action,
    IEnumerable<AccountGoalId>? Goals,
    IEnumerable<CharacterId>? Owners = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<IEnumerable<EventForEventSourceId>, ValidationResult>> Handle(
        WorkspaceContents? workspace, GoalTree? tree, GoldGoalBook? gold, CollectionGoalBook? collections,
        ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false }) return Missing("Workspace");
        if (tree is not { IsDeleted: false }) return Missing("Goal");

        var selected = Goals!.Select(id => tree.Find(id)).ToArray();
        if (selected.Any(goal => goal is null)) return Missing("Goal");
        var goals = selected.OfType<AccountGoal>().ToArray();

        List<object> facts = [];
        switch (Action)
        {
            case GoalBulkEditAction.Owners:
                if (await ChangeOwners(goals, workspace, tree, gold, collections, facts, pipeline, cancellationToken) is { } problem) return problem;
                break;
            case GoalBulkEditAction.Done:
                facts.AddRange(goals.Where(goal => goal.MarkedDoneAt is null).Select(goal => new AccountGoalCompletionMarked(goal.Id, true)));
                break;
            default:
                // A goal below another selected goal leaves the tree with it.
                facts.AddRange(goals.Where(goal => !goals.Any(parent => parent.Id != goal.Id && tree.SubtreeOf(parent.Id).Contains(goal.Id)))
                    .Select(goal => new AccountGoalArchived(goal.Id)));
                break;
        }

        return Record(facts);
    }

    // Every fact is on the workspace stream, so the marker names no other stream.
    Result<IEnumerable<EventForEventSourceId>, ValidationResult> Record(List<object> facts)
    {
        if (facts.Count == 0) return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success([]);
        if (facts.Count > UndoChanges.MaximumChanges) return InvalidSelection();

        var group = Guid.NewGuid();
        return Result<IEnumerable<EventForEventSourceId>, ValidationResult>.Success(
        [
            .. facts.Select(fact => new EventForEventSourceId(WorkspaceId, fact) { Tags = [BulkEditRecorded.TagFor(group)] }),
            new(WorkspaceId, new BulkEditRecorded(group, facts.Count, []))
        ]);
    }

    async Task<ValidationResult?> ChangeOwners(
        AccountGoal[] goals, WorkspaceContents workspace, GoalTree tree, GoldGoalBook? gold, CollectionGoalBook? collections,
        List<object> facts, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        CharacterId[] owners = [.. Owners ?? []];
        if (await OwnersProblem(owners, workspace, pipeline, cancellationToken) is { } refused) return refused;

        foreach (var goal in goals)
        {
            var decision = await new EditAccountGoal(WorkspaceId, goal.Id, goal.Target, owners, null, true)
                .DecideEdit(tree, gold, collections, pipeline, cancellationToken);
            if (decision.TryGetError(out var problem)) return problem;
            if (decision.TryGetResult(out var edited)) facts.AddRange(edited);
        }

        return null;
    }

    // An owner the workspace does not index is refused before any protected read.
    async Task<ValidationResult?> OwnersProblem(CharacterId[] owners, WorkspaceContents workspace, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        foreach (var owner in owners)
        {
            if (!workspace.CharacterIds.Contains(owner.Value) ||
                !await new CheckGoalBulkOwner(WorkspaceId, owner).IsActive(pipeline, cancellationToken))
                return Missing("Character");
        }

        return null;
    }

    internal static bool ValidIds(IEnumerable<Guid?>? ids, int maximum)
    {
        if (ids is null) return false;
        Guid?[] found = [.. ids];
        return found.Length > 0 && found.Length <= maximum && found.All(id => id is not null && id != Guid.Empty) &&
            found.Distinct().Count() == found.Length;
    }

    static ValidationResult InvalidSelection() => ValidationResult.Error("Choose a valid bulk edit of up to 25 changes.", [nameof(Action)]);

    static ValidationResult Missing(string type) => ValidationResult.Error($"{type} not found in this workspace.", [nameof(WorkspaceId)]);
}

public class ApplyGoalBulkEditValidator : CommandValidator<ApplyGoalBulkEdit>
{
    public ApplyGoalBulkEditValidator()
    {
        RuleFor(command => command.Action).Must((command, action) => Enum.IsDefined(action) &&
            ApplyGoalBulkEdit.ValidIds(command.Goals?.Select(id => id?.Value), UndoChanges.MaximumChanges) &&
            (action != GoalBulkEditAction.Owners || command.Owners is null || !command.Owners.Any() ||
                ApplyGoalBulkEdit.ValidIds(command.Owners.Select(id => id?.Value), GoalTree.MaximumOwners)))
            .WithMessage("Choose a valid bulk edit of up to 25 changes.");
    }
}

// Protocol-only protected read of one new owner: an active character of this workspace, as the bulk edit commits.
[Command, ProtocolOnly]
internal sealed record CheckGoalBulkOwner(WorkspaceId WorkspaceId, CharacterId CharacterId)
{
    public bool Handle([LookUpBy(nameof(CharacterId))] CharacterDetail? character)
    {
        GoalOwnerRoster.RequireProtection();
        return character is { RetiredAt: null } && character.WorkspaceId == WorkspaceId;
    }

    internal async Task<bool> IsActive(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        GoalOwnerRoster.RequireProtection();
        var check = await pipeline.Execute(this, cancellationToken);
        if (!check.IsSuccess) throw new GoalOwnerRosterCheckFailed(check);

        return check.ResponsePayload is bool active
            ? active
            : throw new InvalidOperationException("The goal bulk owner check did not return a decision.");
    }
}
