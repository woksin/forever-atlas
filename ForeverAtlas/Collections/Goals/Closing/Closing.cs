using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Collections.Goals.Closing;

[Command]
public record CloseCollectionGoal(WorkspaceId WorkspaceId, CollectionKind Kind, CollectibleId CollectibleId)
{
    public Result<CollectionGoalClosed, ValidationResult> Handle(CollectionGoalBook? book) =>
        book?.Find(Kind, CollectibleId) is null
            ? ValidationResult.Error("Choose an open goal.", [nameof(CollectibleId)])
            : new CollectionGoalClosed(Kind, CollectibleId);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("collection-goal-closed")]
public record CollectionGoalClosed(CollectionKind Kind, CollectibleId CollectibleId);
