using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Collections.Goals.Setting;

[Command]
public record SetCollectionGoal(WorkspaceId WorkspaceId, CollectionKind Kind, CollectibleId CollectibleId, int BlockMinutes, int? SharedRun)
{
    public Result<CollectionGoalSet, ValidationResult> Handle(CollectionGoalBook? book)
    {
        if (book is not { IsDeleted: false }) return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (book.Targets.Length >= 200) return ValidationResult.Error("Close a goal before adding more.", [nameof(WorkspaceId)]);
        if (book.Find(Kind, CollectibleId) is not null) return ValidationResult.Error("This goal is already tracked.", [nameof(CollectibleId)]);
        return new CollectionGoalSet(Kind, CollectibleId, BlockMinutes, SharedRun);
    }
}

public class SetCollectionGoalValidator : CommandValidator<SetCollectionGoal>
{
    public SetCollectionGoalValidator()
    {
        RuleFor(command => command.Kind).IsInEnum();
        RuleFor(command => command.CollectibleId).Must(id => id is { Value: > 0 });
        RuleFor(command => command.BlockMinutes).InclusiveBetween(1, 480);
        RuleFor(command => command.SharedRun).Must(run => run is null or > 0);
    }
}

[EventType("collection-goal-set")]
public record CollectionGoalSet(CollectionKind Kind, CollectibleId CollectibleId, int BlockMinutes, int? SharedRun);
