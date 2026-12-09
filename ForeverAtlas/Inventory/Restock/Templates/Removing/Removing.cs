using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Inventory.Restock.Templates.Removing;

[Command]
public record RemoveRestockTemplate(WorkspaceId WorkspaceId, RestockTemplateId TemplateId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<RestockTemplateRemoved>, ValidationResult> Handle(WorkspaceContents? workspace, RestockTemplateBook? book)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        return Result<IEnumerable<RestockTemplateRemoved>, ValidationResult>.Success(
            book?.Templates.Any(template => template.Id == TemplateId) == true ? [new(TemplateId)] : []);
    }
}

public class RemoveRestockTemplateValidator : CommandValidator<RemoveRestockTemplate>
{
    public RemoveRestockTemplateValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<RestockTemplateId>(command => command.TemplateId).Must(id => id is { Value: var value } && value != Guid.Empty);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("restock-template-removed")]
public record RestockTemplateRemoved(RestockTemplateId TemplateId);
