using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Inventory.Restock.Substitutions.Removing;

[Command]
public record RemoveConsumableGroup(WorkspaceId WorkspaceId, ConsumableGroupId GroupId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<ConsumableGroupRemoved>, ValidationResult> Handle(WorkspaceContents? workspace, ConsumableGroupBook? book)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        return Result<IEnumerable<ConsumableGroupRemoved>, ValidationResult>.Success(book?.Find(GroupId) is null ? [] : [new(WorkspaceId, GroupId)]);
    }
}

public class RemoveConsumableGroupValidator : CommandValidator<RemoveConsumableGroup>
{
    public RemoveConsumableGroupValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<ConsumableGroupId>(command => command.GroupId).Must(id => id is { Value: var value } && value != Guid.Empty);
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("consumable-group-removed")]
public record ConsumableGroupRemoved(WorkspaceId WorkspaceId, ConsumableGroupId GroupId);
