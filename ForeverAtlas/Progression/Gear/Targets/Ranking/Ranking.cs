using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.Targets.Ranking;

[Command]
public record RankGearTarget(WorkspaceId WorkspaceId, CharacterId CharacterId, GearSlot Slot, ItemKey ItemId, int? Rank) : ICanProvideEventSourceId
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
            ? DecideRankChange(list, target)
            : ValidationResult.Error("That gear target is no longer in this workspace.", [nameof(ItemId)]);
    }

    Result<IEnumerable<object>, ValidationResult> DecideRankChange(GearTargetList list, GearTarget target)
    {
        var rankedCount = list.Targets.Count(row => row.CharacterId == CharacterId && row.Slot == target.Slot && row.Rank.HasValue);
        var lastRank = rankedCount + (target.Rank.HasValue ? 0 : 1);
        if (Rank > lastRank)
            return ValidationResult.Error("Choose an available rank for this slot.", [nameof(Rank)]);

        if (Rank == target.Rank) return Result<IEnumerable<object>, ValidationResult>.Success([]);
        object fact = Rank is { } rank
            ? new GearTargetRanked(CharacterId, target.Slot, target.ItemId, rank)
            : new GearTargetUnranked(CharacterId, target.Slot, target.ItemId);
        return Result<IEnumerable<object>, ValidationResult>.Success([fact]);
    }
}

public class RankGearTargetValidator : CommandValidator<RankGearTarget>
{
    public RankGearTargetValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor<GearSlot>(command => command.Slot).Must(slot => slot != null && GearTarget.IsEquipmentSlot(slot.Value));
        RuleFor<ItemKey>(command => command.ItemId).Must(item => item is { Value: > 0 });
        RuleFor(command => command.Rank).InclusiveBetween(1, GearTargetList.MaximumTargets);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gear-target-ranked")]
public record GearTargetRanked(CharacterId CharacterId, int Slot, int ItemId, int Rank);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gear-target-unranked")]
public record GearTargetUnranked(CharacterId CharacterId, int Slot, int ItemId);
