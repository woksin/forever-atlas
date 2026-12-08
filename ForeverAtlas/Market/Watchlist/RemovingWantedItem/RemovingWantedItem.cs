using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Watchlist.RemovingWantedItem;

[Command]
public record RemoveWantedItem(WorkspaceId WorkspaceId, CharacterId OwnerId, ItemKey ItemId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<WantedItemRemoved, ValidationResult> Handle(WorkspaceContents? workspace, WantedList? list)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        var itemNumber = ItemId?.Value ?? 0;
        return list?.Items.Any(item => item.Matches(OwnerId, itemNumber)) == true
            ? new WantedItemRemoved(OwnerId, itemNumber)
            : ValidationResult.Error("That wanted item is no longer in this workspace.", [nameof(ItemId)]);
    }
}

public class RemoveWantedItemValidator : CommandValidator<RemoveWantedItem>
{
    public RemoveWantedItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.OwnerId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.ItemId == null ? 0 : command.ItemId.Value)
            .GreaterThan(0)
            .OverridePropertyName(nameof(RemoveWantedItem.ItemId));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("wanted-item-removed")]
public record WantedItemRemoved(CharacterId OwnerId, int ItemId);
