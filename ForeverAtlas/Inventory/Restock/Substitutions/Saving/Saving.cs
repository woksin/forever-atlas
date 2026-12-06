using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Restock.Substitutions.Saving;

[Command]
public record SaveConsumableGroup(WorkspaceId WorkspaceId, ConsumableGroupId GroupId, string Name, int[] ItemIds) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<ConsumableGroupSaved>, ValidationResult> Handle(WorkspaceContents? workspace, ConsumableGroupBook? book)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        var group = new ConsumableGroup(GroupId, Name, ItemIds).Canonical();
        if (book is not null && !book.Allows(group))
            return ValidationResult.Error($"Choose an unused group name and items not in another group. A workspace holds up to {ConsumableGroup.MaximumGroups} groups.", [nameof(ItemIds)]);

        return Result<IEnumerable<ConsumableGroupSaved>, ValidationResult>.Success(group.SameAs(book?.Find(GroupId)) ? [] : [new(WorkspaceId, group)]);
    }
}

public class SaveConsumableGroupValidator : CommandValidator<SaveConsumableGroup>
{
    public SaveConsumableGroupValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.GroupId).Must(id => id is { Value: var value } && value != Guid.Empty);
        RuleFor(command => command.Name).Must(ConsumableGroup.ValidName).WithMessage("Enter a single-line name of up to 80 characters.");
        RuleFor(command => command.ItemIds).Must(ConsumableGroup.ValidMembers).WithMessage("Enter 2 to 12 distinct positive item IDs.");
    }
}

[EventType("consumable-group-saved")]
public record ConsumableGroupSaved(WorkspaceId WorkspaceId, ConsumableGroup Group);
