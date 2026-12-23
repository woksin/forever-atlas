using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Recap.TimeCapsules.Sealing;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Recap.TimeCapsules.Discarding;

[Command]
[LocalOperation(LocalAccess.Owner)]
public record DiscardTimeCapsule(WorkspaceId WorkspaceId, TimeCapsuleId CapsuleId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<TimeCapsuleDiscarded, ValidationResult> Handle(WorkspaceContents? workspace, TimeCapsuleBook? book)
    {
        if (!CapsuleRules.Active(workspace, WorkspaceId)) return CapsuleSealing.Inactive();
        return book?.Capsules.Any(capsule => capsule.Id == CapsuleId) == true
            ? new TimeCapsuleDiscarded(CapsuleId)
            : ValidationResult.Error("That capsule is no longer in this workspace.", [nameof(CapsuleId)], reasonDetail: "missingCapsule");
    }
}
