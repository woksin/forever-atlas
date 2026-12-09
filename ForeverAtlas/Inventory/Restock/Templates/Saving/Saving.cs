using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Inventory.Restock.Templates.Saving;

[Command]
public record SaveRestockTemplate(WorkspaceId WorkspaceId, RestockTemplateId TemplateId, RestockTemplateName Name, RestockTemplateClass? Class, CharacterRole? Role, RestockTemplateTarget[] Items) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<RestockTemplateSaved, ValidationResult> Handle(WorkspaceContents? workspace, RestockTemplateBook? book)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        if (book is { Templates.Length: >= RestockTemplateBook.MaximumTemplates } && !book.Templates.Any(template => template.Id == TemplateId))
            return ValidationResult.Error($"Remove a template first. The workspace holds up to {RestockTemplateBook.MaximumTemplates} restock templates.", [nameof(TemplateId)]);

        var catalog = (workspace.ItemInfo ?? []).Select(item => item.Id).ToHashSet();
        if (Items.Any(item => !catalog.Contains(ItemInfoId.For(WorkspaceId, item.ItemId).Value)))
            return ValidationResult.Error("Choose each item from this workspace's observed catalog.", [nameof(Items)]);

        return ToEvent();
    }

    internal RestockTemplateSaved ToEvent() => new(TemplateId, Name.Value.Trim(), Clean(Class?.Value), Role,
        [.. Items.Select(item => item with { Note = Clean(item.Note) })]);

    static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public class SaveRestockTemplateValidator : CommandValidator<SaveRestockTemplate>
{
    public SaveRestockTemplateValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<RestockTemplateId>(command => command.TemplateId).Must(id => id is { Value: var value } && value != Guid.Empty);
        RuleFor(command => command.Name == null ? null : command.Name.Value)
            .NotEmpty().MaximumLength(80).Must(SingleLine)
            .OverridePropertyName(nameof(SaveRestockTemplate.Name));
        RuleFor(command => command.Class == null ? null : command.Class.Value)
            .MaximumLength(60).Must(SingleLine)
            .OverridePropertyName(nameof(SaveRestockTemplate.Class));
        RuleFor(command => command.Role).Must(role => role is null || Enum.IsDefined(role.Value));
        RuleFor(command => command).Must(command => !string.IsNullOrWhiteSpace(command.Class?.Value) || command.Role is not null)
            .WithMessage("Choose a class, a role, or both.");
        RuleFor(command => command.Items).Must(items => items is { Length: > 0 and <= RestockTemplateBook.MaximumItemsPerTemplate } &&
            items.All(ValidItem) && items.Select(item => item.ItemId).Distinct().Count() == items.Length)
            .WithMessage($"Choose 1 to {RestockTemplateBook.MaximumItemsPerTemplate} distinct catalog items with positive target quantities (up to 1,000,000) and single-line notes up to 160 characters.");
    }

    static bool ValidItem(RestockTemplateTarget? item) => item is { ItemId: > 0, TargetQuantity: > 0 and <= 1_000_000 } &&
        (item.Note is null || (item.Note.Length <= 160 && SingleLine(item.Note)));

    static bool SingleLine(string? value) => value is null || !value.Any(character => char.IsControl(character) || character is '\u2028' or '\u2029');
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("restock-template-saved")]
public record RestockTemplateSaved(RestockTemplateId TemplateId, string Name, string? Class, CharacterRole? Role, RestockTemplateTarget[] Items);
