using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.DropAttempts.Tracking;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.DropAttempts.MarkingObtained;

[Command]
public record MarkDropTargetObtained(DropTargetId TargetId, CharacterId? CharacterId, DateTimeOffset? ObtainedAt)
{
    public Result<DropTargetMarkedObtained, ValidationResult> Handle(DropTarget? target) =>
        target is null
            ? ValidationResult.Error("The drop target does not exist.", [nameof(TargetId)])
            : target.ManuallyObtained is not null
                ? ValidationResult.Error("The target is already marked obtained.", [nameof(TargetId)])
                : new DropTargetMarkedObtained(CharacterId, ObtainedAt);
}

/// <summary>
/// The player said they have the item. Without a stated time, the event's occurred time is when.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("drop-target-marked-obtained")]
public record DropTargetMarkedObtained(CharacterId? CharacterId, DateTimeOffset? ObtainedAt);
