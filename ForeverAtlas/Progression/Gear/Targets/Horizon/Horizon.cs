using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.Targets.Horizon;

[Command]
public record SetGearTargetHorizon(WorkspaceId WorkspaceId, CharacterId CharacterId, GearSlot Slot, ItemKey ItemId, GearTargetHorizon? Horizon,
    [property: NotAudited] GearTargetSourceNote? SourceNote, [property: NotAudited] GearTargetGuideLink? GuideLink) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<object>, ValidationResult> Handle(WorkspaceContents? workspace, GearTargetList? list,
        [LookUpBy(nameof(CharacterId))] CharacterDetail? character)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        if (character is not { RetiredAt: null } || character.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character from this workspace.", [nameof(CharacterId)]);

        return list?.Find(CharacterId, Slot.Value, ItemId.Value) is { } target
            ? Result<IEnumerable<object>, ValidationResult>.Success([.. ChangesFor(target)])
            : ValidationResult.Error("That gear target is no longer in this workspace.", [nameof(ItemId)]);
    }

    IEnumerable<object> ChangesFor(GearTarget target)
    {
        if (Horizon != target.Horizon)
            yield return new GearTargetHorizonSet(CharacterId, target.Slot, target.ItemId, Horizon);
        var note = string.IsNullOrWhiteSpace(SourceNote?.Value) ? null : SourceNote;
        if (note != target.SourceNote || GuideLink != target.GuideLink)
            yield return new GearTargetSourceNoted(CharacterId, target.Slot, target.ItemId, note, GuideLink);
    }
}

public class SetGearTargetHorizonValidator : CommandValidator<SetGearTargetHorizon>
{
    public SetGearTargetHorizonValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor<GearSlot>(command => command.Slot).Must(slot => slot != null && GearTarget.IsEquipmentSlot(slot.Value));
        RuleFor<ItemKey>(command => command.ItemId).Must(item => item is { Value: > 0 });
        RuleFor(command => command.Horizon).IsInEnum();
        RuleFor<GearTargetSourceNote?>(command => command.SourceNote).Must(note => GearTargetSourceNote.IsValid(note?.Value))
            .WithMessage("Enter a source note of at most 80 characters.");
        RuleFor<GearTargetGuideLink?>(command => command.GuideLink).Must(link => GearTargetGuideLink.IsValid(link?.Value))
            .WithMessage("Enter an absolute HTTPS guide link of at most 300 characters.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gear-target-horizon-set")]
public record GearTargetHorizonSet(CharacterId CharacterId, int Slot, int ItemId, GearTargetHorizon? Horizon);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gear-target-source-noted")]
public record GearTargetSourceNoted(CharacterId CharacterId, int Slot, int ItemId, GearTargetSourceNote? SourceNote, GearTargetGuideLink? GuideLink);
