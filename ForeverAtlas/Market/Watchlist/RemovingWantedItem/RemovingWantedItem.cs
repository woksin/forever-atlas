using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.Watchlist.RemovingWantedItem;

[Command]
public record RemoveWantedItem(WorkspaceId WorkspaceId, CharacterId OwnerId, int ItemId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<WantedItemRemoved, ValidationResult> Handle(WorkspaceContents? workspace, WantedList? list)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        return list?.Items.Any(item => item.Matches(OwnerId, ItemId)) == true
            ? new WantedItemRemoved(OwnerId, ItemId)
            : ValidationResult.Error("That wanted item is no longer in this workspace.", [nameof(ItemId)]);
    }
}

public class RemoveWantedItemValidator : CommandValidator<RemoveWantedItem>
{
    public RemoveWantedItemValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.OwnerId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.ItemId).GreaterThan(0);
    }
}

[EventType("wanted-item-removed")]
public record WantedItemRemoved(CharacterId OwnerId, int ItemId);
