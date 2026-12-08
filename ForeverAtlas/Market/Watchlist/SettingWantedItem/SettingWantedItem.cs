using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Watchlist.SettingWantedItem;

[Command]
public record SetWantedItem(WorkspaceId WorkspaceId, CharacterId OwnerId, ItemKey ItemId, Copper? TargetCopper = null, WantedItemNote? Note = null) : ICanProvideEventSourceId
{
    /// <summary>Refuse to replace an existing entry when importing an item.</summary>
    public bool MustBeNew { get; init; }

    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public async Task<Result<WantedItemSet, ValidationResult>> Handle(
        WorkspaceContents? workspace, WantedList? list, [LookUpBy(nameof(OwnerId))] CharacterDetail? owner,
        ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        if (owner is not { RetiredAt: null } || owner.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character from this workspace.", [nameof(OwnerId)]);

        var itemNumber = ItemId?.Value ?? 0;
        if (!await CheckObservedItem.IsObserved(WorkspaceId, itemNumber, pipeline, cancellationToken))
            return ValidationResult.Error("Choose an item from the observed catalog.", [nameof(ItemId)]);

        if (MustBeNew && list?.Items.Any(item => item.Matches(OwnerId, itemNumber)) is true)
            return ValidationResult.Error("This character already wants this item.", [nameof(ItemId)]);

        if (list?.IsFullFor(OwnerId, itemNumber) is true)
            return ValidationResult.Error($"Remove a wanted item first. The list holds up to {WantedList.MaximumItems} entries.", [nameof(ItemId)]);

        return ToEvent();
    }

    internal WantedItemSet ToEvent() => new(OwnerId, ItemId?.Value ?? 0, TargetCopper?.Value, string.IsNullOrWhiteSpace(Note?.Value) ? null : Note!.Value.Trim());
}

public class SetWantedItemValidator : CommandValidator<SetWantedItem>
{
    public SetWantedItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.OwnerId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.ItemId == null ? 0 : command.ItemId.Value)
            .GreaterThan(0)
            .OverridePropertyName(nameof(SetWantedItem.ItemId));
        RuleFor(command => command.TargetCopper == null ? null : (long?)command.TargetCopper.Value)
            .Must(value => value is null or (> 0 and <= WantedList.MaximumTargetCopper))
            .OverridePropertyName(nameof(SetWantedItem.TargetCopper)).WithName("Target Copper");
        RuleFor(command => command.Note == null ? null : command.Note.Value)
            .MaximumLength(WantedList.MaximumNoteLength).Must(note => note is null || !note.Any(char.IsControl))
            .OverridePropertyName(nameof(SetWantedItem.Note));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("wanted-item-set")]
public record WantedItemSet(CharacterId OwnerId, int ItemId, long? TargetCopper, string? Note);
