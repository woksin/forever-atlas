using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.UpgradeScales.Assigning;

[Command]
public record AssignUpgradeScale(WorkspaceId WorkspaceId, CharacterId CharacterId, UpgradeScaleId? ScaleId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : UpgradeScaleBookId.For(WorkspaceId);

    public Result<UpgradeScaleAssigned, ValidationResult> Handle(
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace,
        [LookUpBy(nameof(CharacterId))] CharacterDirectoryEntry? character,
        UpgradeScaleBook? book)
    {
        if (workspace is not { IsDeleted: false })
        {
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        }
        if (character is null || character.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("Choose a character in this workspace.", [nameof(CharacterId)]);
        }
        if (book is null || (ScaleId is not null && !book.Scales.Any(scale => scale.Id == ScaleId)))
        {
            return ValidationResult.Error("Choose an upgrade scale from this workspace.", [nameof(ScaleId)]);
        }

        return new UpgradeScaleAssigned(CharacterId, ScaleId);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("upgrade-scale-assigned")]
public record UpgradeScaleAssigned(CharacterId CharacterId, UpgradeScaleId? ScaleId);
