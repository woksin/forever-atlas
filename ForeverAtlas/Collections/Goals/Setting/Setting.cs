using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Collections.Goals.Setting;

public record CollectionBlockMinutes(int Value) : ConceptAs<int>(Value);

public record SharedCollectionRun(int Value) : ConceptAs<int>(Value);

[Command]
public record SetCollectionGoal(WorkspaceId WorkspaceId, CollectionKind Kind, CollectibleId CollectibleId, CollectionBlockMinutes BlockMinutes, SharedCollectionRun? SharedRun)
{
    public Result<CollectionGoalSet, ValidationResult> Handle(CollectionGoalBook? book)
    {
        if (book is not { IsDeleted: false }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (book.Targets.Length >= 200) return ValidationResult.Error("Close a goal before adding more.", [nameof(WorkspaceId)]);
        if (book.Find(Kind, CollectibleId) is not null) return ValidationResult.Error("This goal is already tracked.", [nameof(CollectibleId)]);
        return new CollectionGoalSet(Kind, CollectibleId, BlockMinutes.Value, SharedRun?.Value);
    }
}

public class SetCollectionGoalValidator : CommandValidator<SetCollectionGoal>
{
    public SetCollectionGoalValidator()
    {
        RuleFor(command => command.Kind).IsInEnum();
        RuleFor<CollectibleId>(command => command.CollectibleId).Must(id => id is { Value: > 0 });
        RuleFor(command => command.BlockMinutes == null ? 0 : command.BlockMinutes.Value)
            .InclusiveBetween(1, 480)
            .OverridePropertyName(nameof(SetCollectionGoal.BlockMinutes));
        RuleFor<SharedCollectionRun?>(command => command.SharedRun).Must(run => run is null or { Value: > 0 });
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("collection-goal-set")]
public record CollectionGoalSet(CollectionKind Kind, CollectibleId CollectibleId, int BlockMinutes, int? SharedRun);
