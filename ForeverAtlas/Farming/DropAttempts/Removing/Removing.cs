using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Farming.DropAttempts.Tracking;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.DropAttempts.Removing;

[Command]
public record RemoveDropTarget(DropTargetId TargetId)
{
    public Result<DropTargetRemoved, ValidationResult> Handle(DropTarget? target) =>
        target is null
            ? ValidationResult.Error("The drop target does not exist.", [nameof(TargetId)])
            : new DropTargetRemoved();
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("drop-target-removed")]
public record DropTargetRemoved;
