using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Collections.Goals.Marking;

[Command]
public record MarkCollectionProgress(WorkspaceId WorkspaceId, CollectionKind Kind, CollectibleId CollectibleId, bool Acquired)
{
    public Result<CollectionProgressMarked, ValidationResult> Handle(CollectionGoalBook? book)
    {
        var target = book?.Find(Kind, CollectibleId);
        if (target is null || target.ManuallyAcquiredAt.HasValue == Acquired)
            return ValidationResult.Error("Choose an open goal whose progress has changed.", [nameof(CollectibleId)]);
        return new CollectionProgressMarked(Kind, CollectibleId, Acquired);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("collection-progress-marked-manually")]
public record CollectionProgressMarked(CollectionKind Kind, CollectibleId CollectibleId, bool Acquired);
