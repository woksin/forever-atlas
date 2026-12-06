using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Watchlist.SettingWantedItem;

[Command]
public record SetWantedItem(WorkspaceId WorkspaceId, CharacterId OwnerId, int ItemId, long? TargetCopper = null, string? Note = null) : ICanProvideEventSourceId
{
    /// <summary>Refuse to replace an existing entry when importing an item.</summary>
    public bool MustBeNew { get; init; }

    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<WantedItemSet, ValidationResult>> Handle(
        WorkspaceContents? workspace, WantedList? list, [LookUpBy(nameof(OwnerId))] CharacterDetail? owner, IDecisionReads reads)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        if (owner is not { RetiredAt: null } || owner.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character from this workspace.", [nameof(OwnerId)]);

        if ((await reads.Get<ItemInfo>(ItemInfoId.For(WorkspaceId, ItemId).Value)).Instance is not { } observed || observed.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an item from the observed catalog.", [nameof(ItemId)]);

        if (MustBeNew && list?.Items.Any(item => item.Matches(OwnerId, ItemId)) is true)
            return ValidationResult.Error("This character already wants this item.", [nameof(ItemId)]);

        if (list?.IsFullFor(OwnerId, ItemId) is true)
            return ValidationResult.Error($"Remove a wanted item first. The list holds up to {WantedList.MaximumItems} entries.", [nameof(ItemId)]);

        return ToEvent();
    }

    internal WantedItemSet ToEvent() => new(OwnerId, ItemId, TargetCopper, string.IsNullOrWhiteSpace(Note) ? null : Note.Trim());
}

public class SetWantedItemValidator : CommandValidator<SetWantedItem>
{
    public SetWantedItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.OwnerId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.ItemId).GreaterThan(0);
        RuleFor(command => command.TargetCopper).Must(value => value is null or (> 0 and <= WantedList.MaximumTargetCopper));
        RuleFor(command => command.Note).MaximumLength(WantedList.MaximumNoteLength).Must(note => note is null || !note.Any(char.IsControl));
    }
}

[EventType("wanted-item-set")]
public record WantedItemSet(CharacterId OwnerId, int ItemId, long? TargetCopper, string? Note);
